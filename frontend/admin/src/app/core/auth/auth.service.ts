import { HttpBackend, HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthSessionCoordinatorService, SessionMarker } from './auth-session-coordinator.service';
import {
  AccessSession,
  AuthContextChangedError,
  AuthFlowError,
  AuthUser,
  TokenResponse,
  isAdministrator,
} from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  // Session endpoints own their CSRF/rotation flow, avoiding interceptor recursion.
  private readonly http = new HttpClient(inject(HttpBackend));
  private readonly coordinator = inject(AuthSessionCoordinatorService);
  private readonly router = inject(Router);
  private readonly account = signal<AuthUser | null>(null);
  private readonly restoring = signal(true);
  private readonly working = signal(false);
  private readonly message = signal('');
  private access: AccessSession | null = null;
  private initialization?: Promise<void>;
  private renewal?: Promise<AccessSession>;
  private retryAfter = 0;

  readonly user = this.account.asReadonly();
  readonly initializing = this.restoring.asReadonly();
  readonly busy = this.working.asReadonly();
  readonly notice = this.message.asReadonly();
  readonly isAdministrator = computed(() => isAdministrator(this.user()));
  readonly supported = this.coordinator.supported;

  constructor() {
    this.coordinator.changes.pipe(takeUntilDestroyed()).subscribe((marker) => {
      if (
        this.access &&
        (!marker || marker.epoch !== this.access.epoch || marker.phase === 'blocked')
      ) {
        this.clear('تغيّرت جلسة الدخول في تبويب آخر. سجّل الدخول للمتابعة.', true);
      }
    });
  }

  initialize(): Promise<void> {
    if (this.snapshot()) {
      this.restoring.set(false);
      return Promise.resolve();
    }
    return (this.initialization ??= (async () => {
      try {
        await this.refresh();
      } catch (error) {
        this.message.set(
          error instanceof HttpErrorResponse && error.status === 401 ? '' : this.describe(error),
        );
      } finally {
        this.restoring.set(false);
      }
    })());
  }

  async login(userName: string, password: string): Promise<AuthUser> {
    if (this.working()) throw new AuthFlowError('انتظر اكتمال الطلب الحالي.');
    this.working.set(true);
    this.clear('');
    try {
      return await this.coordinator.exclusive(async () => {
        this.checkCooldown();
        const marker = this.coordinator.beginLogin();
        try {
          const csrf = await this.csrf();
          this.assertCurrent(marker.epoch);
          const response = await this.post<TokenResponse>(
            'login',
            { userName: userName.trim(), password },
            csrf,
          );
          const session = await this.loadSession(response, marker.epoch);
          this.coordinator.complete(marker.epoch);
          this.accept(session);
          return session.user;
        } catch (error) {
          this.fail(marker.epoch, error);
          throw error;
        }
      });
    } catch (error) {
      this.message.set(this.describe(error, true));
      throw error;
    } finally {
      this.working.set(false);
      this.restoring.set(false);
    }
  }

  snapshot(): AccessSession | null {
    return this.access && this.isCurrent(this.access) ? this.access : null;
  }

  isCurrent(session: AccessSession): boolean {
    return (
      this.access?.epoch === session.epoch &&
      this.access.user.sessionId === session.user.sessionId &&
      this.coordinator.matches(session.epoch)
    );
  }

  async authorize(): Promise<AccessSession | null> {
    const current = this.snapshot();
    if (!current) return null;
    return current.expiresAt > Date.now() + 5_000 ? current : this.refresh(current);
  }

  refresh(expected: AccessSession | null = null): Promise<AccessSession> {
    if (expected && !this.isCurrent(expected)) return Promise.reject(new AuthContextChangedError());
    if (
      expected &&
      this.access &&
      expected.token !== this.access.token &&
      this.access.expiresAt > Date.now() + 5_000
    ) {
      return Promise.resolve(this.access);
    }
    if (this.renewal) return this.renewal;
    const operation = this.coordinator.exclusive(async () => {
      this.checkCooldown();
      const marker = this.coordinator.initial();
      if (expected && marker.epoch !== expected.epoch) throw new AuthContextChangedError();
      if (marker.phase !== 'active') {
        if (marker.phase === 'pending') this.coordinator.block();
        throw new AuthFlowError('سجّل الدخول من جديد للمتابعة.');
      }
      let rotating = false;
      try {
        const csrf = await this.csrf();
        this.assertCurrent(marker.epoch);
        this.coordinator.pending(marker.epoch);
        rotating = true;
        const response = await this.post<TokenResponse>('refresh', {}, csrf);
        const session = await this.loadSession(response, marker.epoch);
        if (expected && session.user.sessionId !== expected.user.sessionId)
          throw new AuthContextChangedError();
        this.coordinator.complete(marker.epoch);
        this.accept(session);
        return session;
      } catch (error) {
        // Once refresh was sent, an uncertain result must never trigger a blind retry.
        if (rotating) this.fail(marker.epoch, error);
        else this.rememberRateLimit(error);
        throw error;
      }
    });
    this.renewal = operation.finally(() => {
      this.renewal = undefined;
    });
    return this.renewal;
  }

  async logout(): Promise<void> {
    if (this.working()) return;
    const session = this.snapshot();
    this.working.set(true);
    let intent: string | null = null;
    this.clear('جارٍ تسجيل الخروج…', true);
    try {
      let previous: SessionMarker | null = null;
      try {
        previous = this.coordinator.read();
      } catch {
        /* block() can replace a corrupt marker. */
      }
      intent = this.coordinator.block().epoch;
      await this.coordinator.exclusive(async () => {
        if (this.coordinator.read()?.epoch !== intent || !session)
          throw new AuthContextChangedError();
        const csrf = await this.csrf();
        if (this.coordinator.read()?.epoch !== intent) throw new AuthContextChangedError();
        let bearer = session.token;
        if (session.expiresAt <= Date.now() + 2_000) {
          if (previous?.phase !== 'active')
            throw new AuthFlowError('تعذّر تأكيد إلغاء الجلسة على الخادم.');
          const renewed = await this.post<TokenResponse>('refresh', {}, csrf);
          const user = await this.me(renewed.accessToken);
          if (user.sessionId !== session.user.sessionId) throw new AuthContextChangedError();
          bearer = renewed.accessToken;
        }
        if (this.coordinator.read()?.epoch !== intent) throw new AuthContextChangedError();
        await this.post<void>('logout', {}, csrf, bearer);
      });
      this.message.set('تم تسجيل الخروج.');
    } catch (error) {
      this.rememberRateLimit(error);
      this.message.set(
        'تم مسح الجلسة محلياً، ولم يتأكد إلغاؤها على الخادم. سجّل الدخول من جديد للمتابعة.',
      );
    } finally {
      this.working.set(false);
      // A later explicit login in another tab owns its own context.
      let stillOwns = true;
      try {
        stillOwns = !intent || this.coordinator.read()?.epoch === intent;
      } catch {
        /* Local clear still applies. */
      }
      if (stillOwns) await this.router.navigateByUrl('/login');
    }
  }

  reject(session: AccessSession): void {
    if (!this.isCurrent(session)) return;
    try {
      this.coordinator.block();
    } finally {
      this.clear('انتهت الجلسة. سجّل الدخول من جديد.', true);
    }
  }

  private async loadSession(response: TokenResponse, epoch: string): Promise<AccessSession> {
    const expiresAt = Date.parse(response.expiresAt);
    if (
      typeof response.accessToken !== 'string' ||
      !response.accessToken ||
      !Number.isFinite(expiresAt) ||
      expiresAt <= Date.now()
    ) {
      throw new AuthFlowError('تعذّر التحقق من استجابة تسجيل الدخول.');
    }
    this.assertCurrent(epoch);
    const user = await this.me(response.accessToken);
    this.assertCurrent(epoch);
    return { token: response.accessToken, expiresAt, epoch, user };
  }

  private async me(token: string): Promise<AuthUser> {
    const user = await firstValueFrom(
      this.http.get<AuthUser>('/api/v1/auth/me', {
        headers: new HttpHeaders({ Authorization: `Bearer ${token}` }),
        timeout: 15_000,
      }),
    );
    if (
      !user ||
      typeof user.userId !== 'string' ||
      !user.userId ||
      typeof user.userName !== 'string' ||
      !user.userName ||
      typeof user.sessionId !== 'string' ||
      !user.sessionId ||
      !['SuperAdmin', 'MosqueAdmin', 'Teacher', 'Guardian', 'Student'].includes(user.role) ||
      !['global', 'self'].includes(user.scope)
    )
      throw new AuthFlowError('تعذّر التحقق من بيانات الحساب.');
    return user;
  }

  private async csrf(): Promise<string> {
    const response = await firstValueFrom(
      this.http.get<{ token: string }>('/api/v1/auth/csrf-token', {
        timeout: 15_000,
      }),
    );
    if (!response || typeof response.token !== 'string' || !response.token) {
      throw new AuthFlowError('تعذّر تجهيز طلب تسجيل الدخول.');
    }
    return response.token;
  }

  private post<T>(
    action: 'login' | 'refresh' | 'logout',
    body: object,
    csrf: string,
    bearer?: string,
  ): Promise<T> {
    this.checkCooldown();
    let headers = new HttpHeaders({ 'X-CSRF-Token': csrf });
    if (bearer) headers = headers.set('Authorization', `Bearer ${bearer}`);
    return firstValueFrom(
      this.http.post<T>(`/api/v1/auth/${action}`, body, {
        headers,
        withCredentials: true,
        timeout: 15_000,
      }),
    );
  }

  private accept(session: AccessSession): void {
    this.assertCurrent(session.epoch);
    this.access = session;
    this.account.set(session.user);
    this.message.set('');
    if (!isAdministrator(session.user)) void this.router.navigateByUrl('/forbidden');
  }

  private assertCurrent(epoch: string): void {
    if (!this.coordinator.matches(epoch)) throw new AuthContextChangedError();
  }

  private fail(epoch: string, error: unknown): void {
    this.rememberRateLimit(error);
    try {
      if (this.coordinator.matches(epoch)) this.coordinator.block();
    } finally {
      if (!this.access || this.access.epoch === epoch)
        this.clear(this.describe(error), !!this.access);
    }
  }

  private clear(message: string, redirect = false): void {
    this.access = null;
    this.account.set(null);
    this.message.set(message);
    if (redirect) void this.router.navigateByUrl('/login');
  }

  private checkCooldown(): void {
    if (this.retryAfter > Date.now()) {
      throw new AuthFlowError(
        `انتظر ${Math.ceil((this.retryAfter - Date.now()) / 1000)} ثانية قبل المحاولة مجدداً.`,
      );
    }
  }

  private rememberRateLimit(error: unknown): void {
    if (!(error instanceof HttpErrorResponse) || error.status !== 429) return;
    const value = error.headers.get('Retry-After') ?? '';
    const delay = /^\d+$/.test(value) ? Number(value) * 1000 : Date.parse(value) - Date.now();
    this.retryAfter =
      Date.now() + (Number.isFinite(delay) && delay > 0 ? Math.min(delay, 86_400_000) : 30_000);
  }

  private describe(error: unknown, login = false): string {
    if (error instanceof AuthFlowError) return error.message;
    if (error instanceof HttpErrorResponse) {
      this.rememberRateLimit(error);
      if (error.status === 401)
        return login
          ? 'اسم المستخدم أو كلمة المرور غير صحيحة.'
          : 'انتهت الجلسة. سجّل الدخول من جديد.';
      if (error.status === 429) return 'طلبات كثيرة. انتظر المدة المحددة قبل المحاولة مجدداً.';
      if (error.status === 0) return 'تعذّر الاتصال. تحقّق من الشبكة، وقد يلزم تسجيل الدخول من جديد.';
    }
    return 'تعذّر إكمال طلب الجلسة. حاول تسجيل الدخول مجدداً.';
  }
}
