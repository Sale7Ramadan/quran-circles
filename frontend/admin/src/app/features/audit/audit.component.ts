import { Component, computed, inject, linkedSignal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { DialogModule } from 'primeng/dialog';
import { AuthService } from '../../core/auth/auth.service';
import { MosqueContextService } from '../../core/mosque-context.service';
import { IconComponent } from '../../shared/icon.component';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { PageChange, ScopedRead, validPage } from '../../shared/scoped-read';
import { AuditApiService } from './audit.api';
import { actions, differences, localTime } from './audit-field-mapping';
import { auditBase, initialFilters } from './audit.models';

@Component({
  selector: 'app-audit',
  templateUrl: './audit.component.html',
  styleUrl: './audit.component.scss',
  imports: [
    FormsModule,
    RouterLink,
    DialogModule,
    PageControlsComponent,
    RequestFeedbackComponent,
    IconComponent,
  ],
})
export class AuditComponent {
  private readonly api = inject(AuditApiService);
  private readonly auth = inject(AuthService);
  readonly context = inject(MosqueContextService);
  readonly system = computed(() => this.auth.user()?.role === 'SuperAdmin');
  readonly actions = actions;
  readonly choices = Object.entries(actions);
  readonly time = localTime;
  readonly all = linkedSignal(() => {
    this.context.accountKey();
    return !this.context.selected();
  });
  readonly base = computed(() =>
    auditBase(
      this.system(),
      this.system() && this.all() ? null : (this.context.selected()?.id ?? null),
    ),
  );
  readonly scope = computed(() => {
    const key = this.context.accountKey();
    return key && this.base() ? key + ':' + this.base() : null;
  });
  readonly draft = linkedSignal(() => {
    this.scope();
    return initialFilters();
  });
  readonly state = linkedSignal(() => {
    this.scope();
    return { filters: initialFilters(), page: 1, pageSize: 30 };
  });
  readonly invalid = computed(() => {
    const { fromDate, toDate } = this.draft();
    return !!fromDate && !!toDate && fromDate > toDate;
  });
  readonly dirty = computed(
    () => JSON.stringify(this.draft()) !== JSON.stringify(this.state().filters),
  );
  private readonly key = computed(() =>
    this.scope() ? this.scope() + JSON.stringify(this.state()) : null,
  );
  readonly list = new ScopedRead(this.key, () => {
    const { filters, page, pageSize } = this.state();
    return this.api.list(this.base()!, filters, page, pageSize);
  });
  readonly selected = linkedSignal(() => {
    this.key();
    return null as string | null;
  });
  private readonly detailKey = computed(() =>
    this.key() && this.selected() ? this.key() + ':' + this.selected() : null,
  );
  readonly detail = new ScopedRead(this.detailKey, () =>
    this.api.details(this.base()!, this.selected()!),
  );
  readonly changes = computed(() => {
    const value = this.detail.value();
    return value ? differences(value) : [];
  });
  edit(field: keyof ReturnType<typeof initialFilters>, value: string) {
    this.draft.update((filters) => ({ ...filters, [field]: value }));
  }
  apply() {
    if (this.invalid()) return;
    if (!this.dirty() && this.state().page === 1) {
      this.list.reload();
      return;
    }
    this.state.update((state) => ({ ...state, filters: this.draft(), page: 1 }));
  }
  reset() {
    this.draft.set(initialFilters());
    this.apply();
  }
  turn(change: PageChange) {
    if (validPage(change) && !this.dirty()) this.state.update((state) => ({ ...state, ...change }));
  }
}
