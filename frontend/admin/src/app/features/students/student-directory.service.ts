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
  map,
  merge,
  switchMap,
  tap,
} from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { MosqueContextService } from '../../core/mosque-context.service';
import { StudentsApiService } from './students.api';
import { StudentQuery, StudentPage } from './students.models';
import { ApiFailure, apiFailure } from '../../core/http/api-error';
import { EducationLevelsApiService } from '../education-levels/education-levels.api';
import { EducationLevel } from '../education-levels/education-levels.models';

@Injectable()
export class StudentDirectoryService {
  private readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  private readonly api = inject(StudentsApiService);
  private readonly educationApi = inject(EducationLevelsApiService);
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
  readonly country = new FormControl('', { nonNullable: true });
  readonly educationLevels = linkedSignal(() => {
    this.owner();
    return [] as EducationLevel[];
  });
  readonly levelsError = linkedSignal(() => {
    this.owner();
    return null as ApiFailure | null;
  });
  readonly levelsLoading = linkedSignal(() => {
    this.owner();
    return false;
  });
  private readonly levelRequests = new BehaviorSubject(0);
  private readonly defaults: StudentQuery = {
    page: 1,
    pageSize: 30,
    search: '',
    isActive: null,
    gender: null,
    status: null,
    educationLevelId: null,
    country: '',
    sortBy: 'createdAt',
    sortDirection: 'desc',
  };
  readonly query = signal<StudentQuery>({ ...this.defaults });
  readonly result = linkedSignal(() => {
    this.owner();
    return null as StudentPage | null;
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
  private readonly requests = new BehaviorSubject<StudentQuery>({ ...this.defaults });
  private searchOwner: string | null = null;
  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
    toObservable(this.owner)
      .pipe(
        switchMap((owner) =>
          !owner
            ? EMPTY
            : this.levelRequests.pipe(
                switchMap(() => {
                  this.levelsLoading.set(true);
                  this.educationLevels.set([]);
                  return this.educationApi.list(null).pipe(
                    tap((levels) => {
                      if (owner === this.owner()) {
                        this.educationLevels.set(levels);
                        this.levelsError.set(null);
                        this.levelsLoading.set(false);
                      }
                    }),
                    catchError((error) => {
                      if (owner === this.owner()) {
                        this.levelsError.set(apiFailure(error));
                        this.levelsLoading.set(false);
                      }
                      return EMPTY;
                    }),
                  );
                }),
              ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe();
    toObservable(this.owner)
      .pipe(
        switchMap((owner) => {
          this.search.reset('', { emitEvent: false });
          this.country.reset('', { emitEvent: false });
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
                        'تعذّر الوصول إلى طلاب هذا الجامع. اختر جامعاً مخولاً ثم حدّث البيانات.',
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
          this.country.setValue(owner === this.searchOwner ? this.query().country : '', {
            emitEvent: false,
          });
          this.searchOwner = owner;
          return !owner || blocked
            ? EMPTY
            : merge(this.search.valueChanges, this.country.valueChanges).pipe(
                debounceTime(300),
                map(() => ({
                  search: this.search.value.trim(),
                  country: this.country.value.trim(),
                })),
                distinctUntilChanged((a, b) => a.search === b.search && a.country === b.country),
                tap((patch) => {
                  if (owner === this.owner()) this.filter(patch);
                }),
              );
        }),
        takeUntilDestroyed(),
      )
      .subscribe();
  }
  filter(patch: Partial<Omit<StudentQuery, 'page' | 'pageSize'>>) {
    if (!this.canRead() || (patch.search?.length ?? 0) > 200 || (patch.country?.length ?? 0) > 100)
      return;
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
  reloadLevels() {
    if (this.owner() && !this.levelsLoading() && (this.levelsError()?.retryAt ?? 0) <= Date.now())
      this.levelRequests.next(this.levelRequests.value + 1);
  }
  private canRead() {
    return !!this.owner() && !this.blocked();
  }
}
