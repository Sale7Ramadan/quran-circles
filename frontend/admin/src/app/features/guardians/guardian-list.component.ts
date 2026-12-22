import { InputTextModule } from 'primeng/inputtext';
import { Component, computed, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import {
  PageChange,
  ScopedRead,
  bindSearch,
  mosqueScope,
  validPage,
} from '../../shared/scoped-read';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { GuardiansApiService } from './guardians.api';
import { GuardianQuery } from './guardians.models';
@Component({
  selector: 'app-guardian-list',
  imports: [
    InputTextModule,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    PageControlsComponent,
    RequestFeedbackComponent,
  ],
  templateUrl: './guardian-list.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class GuardianListComponent {
  readonly context = inject(MosqueContextService);
  private readonly api = inject(GuardiansApiService);
  readonly owner = mosqueScope();
  private defaults(): GuardianQuery {
    return {
      page: 1,
      pageSize: 30,
      search: '',
      isActive: null,
      sortBy: 'createdAt',
      sortDirection: 'desc',
    };
  }
  readonly query = signal(this.defaults());
  readonly search = new FormControl('', { nonNullable: true });
  readonly read = new ScopedRead(
    this.owner,
    () => this.api.list(this.context.selected()!.id, this.query()),
    () => {},
    () => this.query.set(this.defaults()),
  );
  constructor() {
    bindSearch(
      this.search,
      this.owner,
      this.read.blocked,
      () => this.query().search,
      (search) => this.filter({ search }),
    );
  }
  filter(patch: Partial<GuardianQuery>) {
    if (!this.owner() || this.read.blocked()) return;
    this.query.update((q) => ({ ...q, ...patch, page: 1 }));
    this.read.reload();
  }
  status(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.filter({ isActive: value === '' ? null : value === 'true' });
  }
  sort(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this.filter({
      sortBy: value === 'fullName' ? 'fullName' : 'createdAt',
      sortDirection: value === 'fullName' ? 'asc' : 'desc',
    });
  }
  page(value: PageChange) {
    if (validPage(value) && !this.read.blocked()) {
      this.query.update((q) => ({ ...q, ...value }));
      this.read.reload();
    }
  }
}
