import { DestroyRef, Injectable, computed, inject, linkedSignal, signal } from '@angular/core';
import { toObservable, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import {
  BehaviorSubject,
  EMPTY,
  catchError,
  combineLatest,
  debounceTime,
  distinctUntilChanged,
  switchMap,
  tap,
} from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { MosqueContextService } from '../../core/mosque-context.service';
import { TeachersApiService } from './teachers.api';
import { TeacherQuery, TeacherPage } from './teachers.models';
import { ApiFailure, apiFailure } from '../../core/http/api-error';

@Injectable()
export class TeacherDirectoryService {
  private readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  private readonly api = inject(TeachersApiService);
  readonly mosque = this.context.selected;
  readonly scopeNotice = linkedSignal(() => {
    this.context.accountKey();
    return '';
  });
  readonly owner = computed(() => {
    const account = this.context.accountKey(),
      mosque = this.mosque();
    return account && mosque ? `${account}:${this.auth.user()?.role}:${mosque.id}` : null;
  });
  readonly search = new FormControl('', { nonNullable: true });
  private readonly defaults: TeacherQuery = {
    page: 1,
    pageSize: 30,
    search: '',
    isActive: null,
    gender: null,
    sortBy: 'createdAt',
    sortDirection: 'desc',
  };
  readonly query = signal<TeacherQuery>({ ...this.defaults });
  readonly result = linkedSignal(() => {
    this.owner();
    return null as TeacherPage | null;
  });
  readonly loading = linkedSignal(() => {
    this.owner();
    return true;
  });
  readonly error = linkedSignal(() => {
    this.owner();
    return null as ApiFailure | null;
  });
  readonly blocked = linkedSignal(() => {
    this.owner();
    return false;
  });
  private timer: ReturnType<typeof setTimeout> | undefined;
  private readonly requests = new BehaviorSubject<TeacherQuery>({ ...this.defaults });
  private searchOwner: string | null = null;
  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
    toObservable(this.owner)
      .pipe(
        switchMap((owner) => {
          this.search.reset('', { emitEvent: false });
          this.query.set({ ...this.defaults });
          this.requests.next(this.query());
          clearTimeout(this.timer);
          this.error.set(null);
          this.blocked.set(false);
          if (!owner) {
            this.loading.set(false);
            return EMPTY;
          }
          this.scopeNotice.set('');
          return this.requests.pipe(
            switchMap((query) => {
              if (owner !== this.owner()) return EMPTY;
              this.result.set(null);
              this.loading.set(true);
              const mosqueId = this.mosque()!.id;
              return this.api.list(mosqueId, query).pipe(
                tap((page) => {
                  if (owner !== this.owner()) return;
                  if (query.page > Math.max(1, page.totalPages)) {
                    this.page(Math.max(1, page.totalPages));
                    return;
                  }
                  this.result.set(page);
                  this.loading.set(false);
                  this.error.set(null);
                  this.blocked.set(false);
                }),
                catchError((error) => {
                  if (owner === this.owner()) {
                    this.loading.set(false);
                    const failure = apiFailure(error);
                    this.error.set(failure);
                    if ([403, 404].includes(failure.status)) {
                      this.scopeNotice.set(
                        'تعذّر الوصول إلى معلمي هذا الجامع. اختر جامعاً مخولاً ثم حدّث البيانات.',
                      );
                      this.context.clear();
                    }
                    if (failure.retryAt) {
                      this.blocked.set(true);
                      this.timer = setTimeout(
                        () => {
                          if (this.error() === failure) this.blocked.set(false);
                        },
                        Math.max(0, failure.retryAt - Date.now()),
                      );
                    }
                  }
                  return EMPTY;
                }),
              );
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe();
    combineLatest([toObservable(this.owner), toObservable(this.blocked)])
      .pipe(
        switchMap(([owner, blocked]) => {
          this.search.setValue(owner === this.searchOwner ? this.query().search : '', {
            emitEvent: false,
          });
          this.searchOwner = owner;
          return !owner || blocked
            ? EMPTY
            : this.search.valueChanges.pipe(
                debounceTime(300),
                distinctUntilChanged(),
                tap((search) => {
                  if (owner === this.owner()) this.filter({ search: search.trim() });
                }),
              );
        }),
        takeUntilDestroyed(),
      )
      .subscribe();
  }
  filter(patch: Partial<Omit<TeacherQuery, 'page' | 'pageSize'>>) {
    if (!this.canRead() || (patch.search?.length ?? 0) > 200) return;
    this.query.update((q) => ({ ...q, ...patch, page: 1 }));
    this.requests.next(this.query());
  }
  page(page: number, pageSize = this.query().pageSize) {
    if (!this.canRead() || page < 1 || !Number.isInteger(page) || ![30, 50, 100].includes(pageSize))
      return;
    this.query.update((q) => ({ ...q, page, pageSize }));
    this.requests.next(this.query());
  }
  reload() {
    if (this.canRead()) this.requests.next({ ...this.query() });
  }
  private canRead() {
    return !!this.owner() && !this.blocked();
  }
}
