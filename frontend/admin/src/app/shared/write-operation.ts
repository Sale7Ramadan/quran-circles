import { DestroyRef, inject, linkedSignal } from '@angular/core';
import { Observable, defer } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiFailure, apiFailure } from '../core/http/api-error';
import { AuthFlowError } from '../core/auth/auth.models';

// A write's UI lifecycle only. Resource rules and HTTP remain in each feature.
export class WriteOperation {
  private readonly destroyRef = inject(DestroyRef);
  private timer: ReturnType<typeof setTimeout> | undefined;
  private readonly state = linkedSignal(() => {
    this.scope();
    return { busy: false, blocked: false, failure: null as ApiFailure | null, notice: '' };
  });
  readonly status = this.state.asReadonly();

  constructor(
    private readonly scope: () => string | null,
    private readonly allowed: () => boolean,
    private readonly denied: () => void = () => {},
  ) {
    this.destroyRef.onDestroy(() => clearTimeout(this.timer));
  }

  reset(keepNotice = false): void {
    clearTimeout(this.timer);
    const notice = keepNotice ? this.state().notice : '';
    this.state.set({ busy: false, blocked: false, failure: null, notice });
  }

  clearFieldFailure(): void {
    const value = this.state();
    if (!value.busy && !value.blocked && Object.keys(value.failure?.fieldErrors ?? {}).length) {
      this.state.set({ ...value, failure: null });
    }
  }

  run<T>(request: () => Observable<T>, accepted: (value: T) => void): void {
    if (!this.scope() || !this.allowed() || this.state().busy || this.state().blocked) return;
    const pending = { busy: true, blocked: false, failure: null, notice: '' };
    this.state.set(pending);
    defer(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (value) => {
          if (this.state() !== pending || !this.scope() || !this.allowed()) return;
          this.state.set({
            busy: false,
            blocked: false,
            failure: null,
            notice: 'تمت العملية بنجاح.',
          });
          accepted(value);
        },
        error: (error: unknown) => {
          if (this.state() !== pending || !this.scope()) return;
          this.report(error, true);
        },
      });
  }

  report(error: unknown, writing = false, message?: string): void {
    const failure = apiFailure(error);
    const uncertain =
      writing &&
      !(error instanceof AuthFlowError) &&
      (failure.status === 0 ||
        (failure.status >= 200 && failure.status < 300) ||
        failure.status === 408 ||
        failure.status >= 500);
    if (uncertain)
      failure.message = 'لم تتأكد نتيجة الحفظ. أعد قراءة البيانات وتحقق منها قبل أي محاولة جديدة.';
    if (message) failure.message = message;
    const failed = {
      busy: false,
      blocked:
        uncertain ||
        [401, 403, 404, 429].includes(failure.status) ||
        (failure.status === 409 && !failure.fieldErrors['userName']),
      failure,
      notice: writing ? '' : this.state().notice,
    };
    this.state.set(failed);
    if ([401, 403, 404].includes(failure.status)) this.denied();
    if (failure.retryAt) {
      this.timer = setTimeout(
        () => {
          if (this.state() === failed) this.state.update((value) => ({ ...value, blocked: false }));
        },
        Math.max(0, failure.retryAt - Date.now()),
      );
    }
  }
}
