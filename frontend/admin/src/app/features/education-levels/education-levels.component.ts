import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BehaviorSubject, EMPTY, catchError, forkJoin, map, of, switchMap, tap } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { AuthService } from '../../core/auth/auth.service';
import { MosqueContextService } from '../../core/mosque-context.service';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { WriteOperation } from '../../shared/write-operation';
import { EducationLevelsApiService } from './education-levels.api';
import { EducationLevel, EducationLevelFields } from './education-levels.models';

@Component({
  selector: 'app-education-levels',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    RequestFeedbackComponent,
  ],
  templateUrl: './education-levels.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class EducationLevelsComponent {
  private readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  private readonly api = inject(EducationLevelsApiService);
  readonly scope = computed(() => {
    const owner = this.context.accountKey();
    return owner ? `${owner}:${this.auth.user()?.role}` : null;
  });
  readonly canChangeStatus = computed(
    () => !!this.scope() && this.auth.user()?.role === 'SuperAdmin',
  );
  private readonly mosqueAdminCanWrite = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly canWrite = computed(() => this.canChangeStatus() || this.mosqueAdminCanWrite());
  readonly rows = linkedSignal(() => {
    this.scope();
    return [] as EducationLevel[];
  });
  readonly base = linkedSignal(() => {
    this.scope();
    return null as EducationLevel | null;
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
      this.rows.set([]);
      this.base.set(null);
      this.ready.set(false);
      this.form.reset();
    },
  );
  readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)],
    }),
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
    editing: number | null;
  }>({ isActive: null, editing: null });
  constructor() {
    toObservable(this.scope)
      .pipe(
        switchMap((owner) => {
          this.isActive.set(null);
          this.reads.next({ isActive: null, editing: null });
          this.rows.set([]);
          this.base.set(null);
          this.form.reset({ name: '', displayOrder: 0 });
          this.write.reset();
          if (!owner) return EMPTY;
          return this.reads.pipe(
            switchMap((query) => {
              this.loading.set(true);
              this.ready.set(false);
              this.rows.set([]);
              this.action.set(null);
              return forkJoin({
                rows: this.api.list(query.isActive),
                canWrite: this.canChangeStatus()
                  ? of(true)
                  : this.api.permissions().pipe(map((permissions) => permissions.canWrite)),
              }).pipe(
                tap(({ rows, canWrite }) => {
                  if (owner !== this.scope()) return;
                  this.mosqueAdminCanWrite.set(!this.canChangeStatus() && canWrite);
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
  edit(row: EducationLevel) {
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
    const fields: EducationLevelFields = {
      name: this.form.controls.name.value.trim(),
      displayOrder: this.form.controls.displayOrder.value!,
    };
    const base = this.base();
    if (!base) {
      this.write.run(
        () => this.api.create(fields),
        (created) => {
          this.isActive.set(null);
          this.reads.next({ isActive: null, editing: created.id });
        },
      );
      return;
    }
    const patch: Partial<EducationLevelFields> & { version: number } = { version: base.version };
    if (fields.name !== base.name) patch.name = fields.name;
    if (fields.displayOrder !== base.displayOrder) patch.displayOrder = fields.displayOrder;
    this.write.run(
      () => this.api.patch(base.id, patch),
      (saved) => this.reads.next({ isActive: this.isActive(), editing: saved.id }),
    );
  }
  requestAction(action: 'delete' | 'toggle') {
    if (this.base() && this.canChangeStatus() && this.canEdit()) this.action.set(action);
  }
  cancelAction() {
    if (!this.write.status().busy) this.action.set(null);
  }
  confirmAction() {
    const base = this.base(),
      action = this.action();
    if (!base || !action || !this.canChangeStatus() || !this.canEdit()) return;
    this.write.run(
      () => {
        this.action.set(null);
        return action === 'delete'
          ? this.api.remove(base.id, base.version)
          : this.api.setActive(base.id, base.version, !base.isActive);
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
  private loadForm(base: EducationLevel | null) {
    this.base.set(base);
    this.action.set(null);
    this.form.reset({ name: base?.name ?? '', displayOrder: base?.displayOrder ?? 0 });
  }
}
