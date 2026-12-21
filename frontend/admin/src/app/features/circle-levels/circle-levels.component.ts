import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BehaviorSubject, EMPTY, catchError, switchMap, tap } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { AuthService } from '../../core/auth/auth.service';
import { MosqueContextService } from '../../core/mosque-context.service';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { WriteOperation } from '../../shared/write-operation';
import { CircleLevelsApiService } from './circle-levels.api';
import { CircleLevel, CircleLevelFields } from './circle-levels.models';

@Component({
  selector: 'app-circle-levels',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    RequestFeedbackComponent,
  ],
  templateUrl: './circle-levels.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class CircleLevelsComponent {
  private readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  private readonly api = inject(CircleLevelsApiService);
  readonly mosque = this.context.selected;
  readonly scopeNotice = linkedSignal(() => {
    this.context.accountKey();
    return '';
  });
  readonly scope = computed(() => {
    const owner = this.context.accountKey(),
      mosque = this.mosque();
    return owner && mosque ? `${owner}:${this.auth.user()?.role}:${mosque.id}` : null;
  });
  readonly canWrite = computed(() => !!this.scope());
  readonly rows = linkedSignal(() => {
    this.scope();
    return [] as CircleLevel[];
  });
  readonly base = linkedSignal(() => {
    this.scope();
    return null as CircleLevel | null;
  });
  readonly ready = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly loading = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly isActive = signal<boolean | null>(null);
  readonly action = linkedSignal(() => {
    this.scope();
    this.base()?.id;
    return null as 'delete' | 'toggle' | null;
  });
  readonly write = new WriteOperation(
    this.scope,
    () => this.canWrite() && this.ready(),
    () => {
      this.scopeNotice.set('تعذّر الوصول إلى المستويات المطلوبة. اختر جامعاً مخولاً ثم حدّث البيانات.');
      this.rows.set([]);
      this.base.set(null);
      this.ready.set(false);
      this.form.reset();
      this.context.clear();
    },
  );
  readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)],
    }),
    description: new FormControl('', { nonNullable: true }),
    displayOrder: new FormControl<number | null>(0, {
      validators: [
        Validators.required,
        Validators.min(0),
        Validators.max(2147483647),
        Validators.pattern(/^\d+$/),
      ],
    }),
  });
  private readonly reads = new BehaviorSubject<{
    isActive: boolean | null;
    editing: string | null;
  }>({ isActive: null, editing: null });
  constructor() {
    toObservable(this.scope)
      .pipe(
        switchMap((owner) => {
          this.isActive.set(null);
          this.reads.next({ isActive: null, editing: null });
          this.rows.set([]);
          this.base.set(null);
          this.form.reset({ name: '', description: '', displayOrder: 0 });
          this.write.reset();
          const mosqueId = this.mosque()?.id;
          if (!owner || !mosqueId) return EMPTY;
          this.scopeNotice.set('');
          return this.reads.pipe(
            switchMap((query) => {
              this.loading.set(true);
              this.ready.set(false);
              this.rows.set([]);
              this.action.set(null);
              return this.api.list(mosqueId, query.isActive).pipe(
                tap((rows) => {
                  if (owner !== this.scope()) return;
                  this.rows.set(rows);
                  this.loadForm(rows.find((row) => row.id === query.editing) ?? null);
                  this.loading.set(false);
                  this.ready.set(true);
                  this.write.reset(true);
                }),
                catchError((error) => {
                  if (owner === this.scope()) {
                    this.loading.set(false);
                    this.write.report(error);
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
  }
  reload() {
    if (this.canRead())
      this.reads.next({ isActive: this.isActive(), editing: this.base()?.id ?? null });
  }
  filter(event: Event) {
    if (!this.canRead() || this.write.status().blocked) return;
    const value = (event.target as HTMLSelectElement).value;
    const isActive = value === '' ? null : value === 'true';
    this.isActive.set(isActive);
    this.reads.next({ isActive, editing: null });
  }
  edit(row: CircleLevel) {
    if (this.canEdit()) {
      this.loadForm({ ...row });
      this.write.reset();
    }
  }
  startNew() {
    if (this.canEdit()) {
      this.loadForm(null);
      this.write.reset();
    }
  }
  save() {
    this.form.markAllAsTouched();
    if (this.form.invalid || !this.canEdit()) return;
    const mosqueId = this.mosque()?.id;
    if (!mosqueId) return;
    const fields: CircleLevelFields = {
      name: this.form.controls.name.value.trim(),
      description: this.form.controls.description.value.trim() || null,
      displayOrder: this.form.controls.displayOrder.value!,
    };
    const base = this.base();
    if (!base) {
      this.write.run(
        () => this.api.create(mosqueId, fields),
        (created) => {
          this.isActive.set(null);
          this.reads.next({ isActive: null, editing: created.id });
        },
      );
      return;
    }
    const patch: Partial<CircleLevelFields> & { version: number } = { version: base.version };
    if (fields.name !== base.name) patch.name = fields.name;
    if (fields.description !== base.description) patch.description = fields.description;
    if (fields.displayOrder !== base.displayOrder) patch.displayOrder = fields.displayOrder;
    this.write.run(
      () => this.api.patch(mosqueId, base.id, patch),
      (saved) => this.reads.next({ isActive: this.isActive(), editing: saved.id }),
    );
  }
  requestAction(action: 'delete' | 'toggle') {
    if (this.base() && this.canEdit()) this.action.set(action);
  }
  cancelAction() {
    if (!this.write.status().busy) this.action.set(null);
  }
  confirmAction() {
    const base = this.base(),
      action = this.action(),
      mosqueId = this.mosque()?.id;
    if (!base || !action || !mosqueId || !this.canEdit()) return;
    this.write.run(
      () => {
        this.action.set(null);
        return action === 'delete'
          ? this.api.remove(mosqueId, base.id, base.version)
          : this.api.setActive(mosqueId, base.id, base.version, !base.isActive);
      },
      () =>
        this.reads.next({
          isActive: this.isActive(),
          editing: action === 'delete' ? null : base.id,
        }),
    );
  }
  private canRead() {
    return (
      !!this.scope() &&
      !this.write.status().busy &&
      !(this.write.status().failure?.status === 429 && this.write.status().blocked)
    );
  }
  private canEdit() {
    return (
      this.canWrite() && this.ready() && !this.write.status().busy && !this.write.status().blocked
    );
  }
  private loadForm(base: CircleLevel | null) {
    this.base.set(base);
    this.action.set(null);
    this.form.reset({
      name: base?.name ?? '',
      description: base?.description ?? '',
      displayOrder: base?.displayOrder ?? 0,
    });
  }
}
