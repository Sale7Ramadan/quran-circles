import { DestroyRef, Signal, computed, inject, linkedSignal } from '@angular/core';
import { AuthService } from '../core/auth/auth.service';
import { MosqueContextService } from '../core/mosque-context.service';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import {
  BehaviorSubject,
  EMPTY,
  Observable,
  catchError,
  combineLatest,
  debounceTime,
  defer,
  distinctUntilChanged,
  switchMap,
  tap,
} from 'rxjs';
import { ApiFailure, apiFailure } from '../core/http/api-error';

export interface Page<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}
export interface PageChange {
  page: number;
  pageSize: number;
}
export function validPage(value: PageChange) {
  return Number.isInteger(value.page) && value.page > 0 && [30, 50, 100].includes(value.pageSize);
}
export function mosqueScope(resource: () => string = () => '') {
  const context = inject(MosqueContextService),
    auth = inject(AuthService);
  return computed(() => {
    const owner = context.accountKey(),
      mosque = context.selected();
    return owner && mosque ? `${owner}:${auth.user()?.role}:${mosque.id}:${resource()}` : null;
  });
}

// View state for one scoped read. HTTP and resource rules stay in the feature.
export class ScopedRead<T> {
  private readonly destroy = inject(DestroyRef);
  readonly value = linkedSignal(() => {
    this.scope();
    return null as T | null;
  });
  readonly loading = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly failure = linkedSignal(() => {
    this.scope();
    return null as ApiFailure | null;
  });
  readonly blocked = linkedSignal(() => {
    this.scope();
    return false;
  });
  private readonly requests = new BehaviorSubject(0);
  private timer: ReturnType<typeof setTimeout> | undefined;
  constructor(
    private readonly scope: Signal<string | null>,
    request: () => Observable<T>,
    accepted: (value: T) => void = () => {},
    reset: () => void = () => {},
    denied: () => void = () => {},
  ) {
    this.destroy.onDestroy(() => clearTimeout(this.timer));
    toObservable(scope)
      .pipe(
        switchMap((owner) => {
          clearTimeout(this.timer);
          this.value.set(null);
          this.failure.set(null);
          this.blocked.set(false);
          reset();
          if (!owner) {
            this.loading.set(false);
            return EMPTY;
          }
          return this.requests.pipe(
            switchMap(() => {
              if (owner !== scope()) return EMPTY;
              this.value.set(null);
              this.loading.set(true);
              return defer(request).pipe(
                tap((value) => {
                  if (owner !== scope()) return;
                  this.value.set(value);
                  this.loading.set(false);
                  this.failure.set(null);
                  this.blocked.set(false);
                  accepted(value);
                }),
                catchError((error) => {
                  if (owner === scope()) {
                    const failure = apiFailure(error);
                    this.failure.set(failure);
                    this.loading.set(false);
                    if ([401, 403, 404].includes(failure.status)) denied();
                    if (failure.retryAt) {
                      this.blocked.set(true);
                      this.timer = setTimeout(
                        () => {
                          if (this.failure() === failure) this.blocked.set(false);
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
        takeUntilDestroyed(this.destroy),
      )
      .subscribe();
  }
  reload() {
    if (this.scope() && !this.blocked()) this.requests.next(this.requests.value + 1);
  }
}

export function bindSearch(
  control: FormControl<string>,
  scope: Signal<string | null>,
  blocked: Signal<boolean>,
  applied: () => string,
  apply: (value: string) => void,
) {
  let previous: string | null = null;
  combineLatest([toObservable(scope), toObservable(blocked)])
    .pipe(
      switchMap(([owner, limited]) => {
        control.setValue(owner === previous ? applied() : '', { emitEvent: false });
        previous = owner;
        return !owner || limited
          ? EMPTY
          : control.valueChanges.pipe(
              debounceTime(300),
              distinctUntilChanged(),
              tap((value) => {
                if (owner === scope() && !blocked()) apply(value.trim());
              }),
            );
      }),
      takeUntilDestroyed(),
    )
    .subscribe();
}
