import { Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { BehaviorSubject, EMPTY, catchError, interval, merge, switchMap, tap } from 'rxjs';
import { ApiFailure, apiFailure } from '../../core/http/api-error';
import { MosqueContextService } from '../../core/mosque-context.service';
import { MosquesApiService } from './mosques.api';
import { MosqueListQuery, MosqueListResponse, defaultMosqueQuery } from './mosques.models';

interface DirectoryPage {
  owner: string | null;
  status: 'loading' | 'ready' | 'error';
  result: MosqueListResponse | null;
  error: ApiFailure | null;
}

interface SelectionState {
  owner: string | null;
  pendingId: string | null;
  error: ApiFailure | null;
}

// Page-local state: destroyed on navigation. The chosen mosque alone lives in the shared context.
@Injectable()
export class MosqueDirectoryService {
  private readonly api = inject(MosquesApiService);
  readonly context = inject(MosqueContextService);
  private readonly filters = signal<MosqueListQuery>({ ...defaultMosqueQuery });
  private readonly requests = new BehaviorSubject(this.filters());
  private readonly selections = new BehaviorSubject<string | null>(null);
  private readonly pageState = signal<DirectoryPage>({
    owner: null,
    status: 'loading',
    result: null,
    error: null,
  });
  private readonly selectionState = signal<SelectionState>({
    owner: null,
    pendingId: null,
    error: null,
  });
  private readonly retryAt = signal(0);
  private readonly now = signal(Date.now());
  private autoAttempted: string | null = null;
  readonly query = this.filters.asReadonly();
  readonly retrySeconds = computed(() =>
    Math.max(0, Math.ceil((this.retryAt() - this.now()) / 1_000)),
  );
  readonly page = computed<DirectoryPage>(() => {
    const state = this.pageState();
    return state.owner === this.context.accountKey()
      ? state
      : { owner: null, status: 'loading', result: null, error: null };
  });
  readonly selection = computed<SelectionState>(() => {
    const state = this.selectionState();
    return state.owner === this.context.accountKey()
      ? state
      : { owner: null, pendingId: null, error: null };
  });

  constructor() {
    interval(1_000)
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.now.set(Date.now()));
    toObservable(this.context.accountKey)
      .pipe(
        switchMap((owner) => {
          // switchMap has already cancelled both streams belonging to the previous account.
          this.filters.set({ ...defaultMosqueQuery });
          this.requests.next(this.filters());
          this.selections.next(this.context.selected()?.id ?? null);
          this.retryAt.set(0);
          this.autoAttempted = null;
          this.pageState.set({ owner, status: 'loading', result: null, error: null });
          this.selectionState.set({ owner, pendingId: null, error: null });
          if (!owner) return EMPTY;
          return merge(
            this.requests.pipe(switchMap((query) => this.loadPage(owner, query))),
            this.selections.pipe(switchMap((id) => this.loadSelection(owner, id))),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe();
  }

  filter(changes: Partial<Omit<MosqueListQuery, 'page' | 'pageSize'>>): void {
    this.request({ ...this.query(), ...changes, page: 1 });
  }

  paginate(page: number, pageSize: number): void {
    if (
      !Number.isInteger(page) ||
      page < 1 ||
      !Number.isInteger(pageSize) ||
      pageSize < 1 ||
      pageSize > 100
    )
      return;
    this.request({ ...this.query(), page, pageSize });
  }

  reload(): void {
    if (!this.canRequest()) return;
    const selectedId = this.context.selected()?.id;
    this.requests.next({ ...this.query() });
    if (selectedId) this.selections.next(selectedId);
  }

  choose(id: string): void {
    if (this.canRequest()) this.selections.next(id);
  }

  private request(query: MosqueListQuery): void {
    if (!this.canRequest()) return;
    this.filters.set(query);
    this.requests.next(query);
  }

  private canRequest(): boolean {
    this.now.set(Date.now());
    return !!this.context.accountKey() && this.retryAt() <= Date.now();
  }

  private loadPage(owner: string, query: MosqueListQuery) {
    if (owner !== this.context.accountKey()) return EMPTY;
    this.pageState.set({ owner, status: 'loading', result: null, error: null });
    return this.api.list(query).pipe(
      tap((result) => {
        if (owner !== this.context.accountKey()) return;
        if (result.items.length === 0 && query.page > Math.max(1, result.totalPages)) {
          this.request({ ...query, page: Math.max(1, result.totalPages) });
          return;
        }
        this.pageState.set({ owner, status: 'ready', result, error: null });
        const unfiltered = !query.search.trim() && query.isActive === null;
        if (unfiltered && result.totalCount === 0) {
          this.selections.next(null);
          this.context.clear();
        }
        // A single search match is not proof that the account has only one mosque.
        if (
          unfiltered &&
          result.totalCount === 1 &&
          result.items.length === 1 &&
          !this.context.selected() &&
          !this.selection().pendingId &&
          this.autoAttempted !== result.items[0]!.id
        ) {
          this.autoAttempted = result.items[0]!.id;
          this.choose(this.autoAttempted);
        }
      }),
      catchError((error: unknown) => {
        if (owner === this.context.accountKey()) {
          const failure = this.failure(error);
          this.pageState.set({ owner, status: 'error', result: null, error: failure });
          if ([401, 403, 404].includes(failure.status)) {
            this.selections.next(null);
            this.context.clear();
          }
        }
        return EMPTY;
      }),
    );
  }

  private loadSelection(owner: string, id: string | null) {
    this.selectionState.set({ owner, pendingId: null, error: null });
    if (!id || owner !== this.context.accountKey()) return EMPTY;
    this.context.clear();
    this.selectionState.set({ owner, pendingId: id, error: null });
    return this.api.get(id).pipe(
      tap((mosque) => {
        if (owner !== this.context.accountKey()) return;
        this.context.select(mosque, owner);
        this.selectionState.set({ owner, pendingId: null, error: null });
      }),
      catchError((error: unknown) => {
        if (owner === this.context.accountKey()) {
          this.context.clear();
          this.selectionState.set({ owner, pendingId: null, error: this.failure(error) });
        }
        return EMPTY;
      }),
    );
  }

  private failure(error: unknown): ApiFailure {
    const failure = apiFailure(error);
    if (failure.retryAt) {
      this.now.set(Date.now());
      this.retryAt.set(Math.max(this.retryAt(), failure.retryAt));
    }
    return failure;
  }
}
