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
import { MosqueAdminsApiService } from './mosque-admins.api';
import { AdminQuery, MosqueAdminPage } from './mosque-admins.models';
import { ApiFailure, apiFailure } from '../../core/http/api-error';

@Injectable()
export class MosqueAdminDirectoryService {
  private readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  private readonly api = inject(MosqueAdminsApiService);
  readonly owner = computed(() =>
    this.auth.user()?.role === 'SuperAdmin' ? this.context.accountKey() : null,
  );
  readonly search = new FormControl('', { nonNullable: true });
  private readonly defaults: AdminQuery = {
    page: 1,
    pageSize: 30,
    search: '',
    isActive: null,
    sortBy: 'createdAt',
    sortDirection: 'desc',
  };
  readonly query = signal<AdminQuery>({ ...this.defaults });
  readonly result = linkedSignal(() => {
    this.owner();
    return null as MosqueAdminPage | null;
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
  private readonly requests = new BehaviorSubject<AdminQuery>({ ...this.defaults });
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
          return this.requests.pipe(
            switchMap((query) => {
              if (owner !== this.owner()) return EMPTY;
              this.result.set(null);
              this.loading.set(true);
              return this.api.list(query).pipe(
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
  filter(patch: Partial<Omit<AdminQuery, 'page' | 'pageSize'>>) {
    if (!this.canRead()) return;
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
