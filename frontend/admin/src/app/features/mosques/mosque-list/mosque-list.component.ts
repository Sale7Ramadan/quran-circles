import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { EMPTY, combineLatest, debounceTime, distinctUntilChanged, map, switchMap } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { PaginatorModule, PaginatorState } from 'primeng/paginator';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { MosqueDirectoryService } from '../mosque-directory.service';

@Component({
  selector: 'app-mosque-list',
  imports: [
    ReactiveFormsModule,
    ButtonModule,
    InputTextModule,
    MessageModule,
    PaginatorModule,
    TableModule,
    TagModule,
    RouterLink,
  ],
  providers: [MosqueDirectoryService],
  templateUrl: './mosque-list.component.html',
  styleUrl: './mosque-list.component.scss',
})
export class MosqueListComponent {
  protected readonly auth = inject(AuthService);
  protected readonly directory = inject(MosqueDirectoryService);
  protected readonly search = new FormControl('', { nonNullable: true });
  private searchOwner: string | null = null;

  constructor() {
    combineLatest([
      toObservable(this.directory.context.accountKey),
      toObservable(computed(() => this.directory.retrySeconds() > 0)),
    ])
      .pipe(
        switchMap(([owner, blocked]) => {
          // Cancel a queued search on account change or rate limiting, including its captured text.
          this.search.setValue(owner === this.searchOwner ? this.directory.query().search : '', {
            emitEvent: false,
          });
          this.searchOwner = owner;
          if (!owner || blocked) return EMPTY;
          return this.search.valueChanges.pipe(
            debounceTime(300),
            distinctUntilChanged(),
            map((search) => ({ owner, search })),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe(({ owner, search }) => {
        if (owner === this.directory.context.accountKey())
          this.directory.filter({ search: search.trim() });
      });
  }

  protected changeStatus(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.directory.filter({ isActive: value === '' ? null : value === 'active' });
  }

  protected changeSort(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    if (value === 'name-asc' || value === 'name-desc')
      this.directory.filter({
        sortBy: 'name',
        sortDirection: value === 'name-asc' ? 'asc' : 'desc',
      });
    else
      this.directory.filter({
        sortBy: 'createdAt',
        sortDirection: value === 'oldest' ? 'asc' : 'desc',
      });
  }

  protected pageChanged(event: PaginatorState): void {
    const size = event.rows ?? this.directory.query().pageSize;
    this.directory.paginate(Math.floor((event.first ?? 0) / size) + 1, size);
  }
}
