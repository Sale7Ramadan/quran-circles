import { Component, computed, inject, linkedSignal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BehaviorSubject, EMPTY, catchError, map, switchMap, tap } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { AuthService } from '../../../core/auth/auth.service';
import { MosqueContextService } from '../../../core/mosque-context.service';
import { RequestFeedbackComponent } from '../../../shared/request-feedback.component';
import { WriteOperation } from '../../../shared/write-operation';
import { MosqueAssignmentsComponent } from '../../mosque-admins/mosque-assignments.component';
import { MosquesApiService } from '../mosques.api';
import { MosqueDetails, MosqueFields } from '../mosques.models';

@Component({
  selector: 'app-mosque-editor',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    RequestFeedbackComponent,
    MosqueAssignmentsComponent,
  ],
  templateUrl: './mosque-editor.component.html',
  styleUrl: '../../../shared/admin-pages.scss',
})
export class MosqueEditorComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(MosquesApiService);
  protected readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('id'))), {
    initialValue: this.route.snapshot.paramMap.get('id'),
  });
  readonly isSuper = computed(() => this.auth.user()?.role === 'SuperAdmin');
  readonly scope = computed(() => {
    const owner = this.context.accountKey();
    return owner && (this.id() || this.isSuper())
      ? `${owner}:${this.auth.user()?.role}:${this.id() ?? 'new'}`
      : null;
  });
  readonly record = linkedSignal(() => {
    this.scope();
    return null as MosqueDetails | null;
  });
  readonly ready = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly loading = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly write = new WriteOperation(
    this.scope,
    () => !!this.scope() && this.ready(),
    () => {
      this.record.set(null);
      this.ready.set(false);
      this.form.reset();
      if (this.context.selected()?.id === this.id()) this.context.clear();
    },
  );
  private readonly reloads = new BehaviorSubject(0);
  readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(200)],
    }),
    description: new FormControl('', { nonNullable: true }),
    address: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] }),
    phoneNumber: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
    isActive: new FormControl(true, { nonNullable: true }),
  });
  constructor() {
    toObservable(this.scope)
      .pipe(
        switchMap((owner) => {
          this.form.reset({
            name: '',
            description: '',
            address: '',
            phoneNumber: '',
            isActive: true,
          });
          this.record.set(null);
          this.write.reset();
          if (!owner) return EMPTY;
          return this.reloads.pipe(
            switchMap(() => {
              this.ready.set(false);
              this.record.set(null);
              const id = this.id();
              if (!id) {
                this.ready.set(true);
                return EMPTY;
              }
              this.loading.set(true);
              return this.api.get(id).pipe(
                tap((value) => {
                  if (owner === this.scope()) {
                    this.accept(value);
                    this.write.reset(true);
                  }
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
    if (
      !this.write.status().busy &&
      !(this.write.status().failure?.status === 429 && this.write.status().blocked)
    )
      this.reloads.next(this.reloads.value + 1);
  }
  save() {
    this.form.markAllAsTouched();
    if (this.form.invalid || !this.ready()) return;
    const value = this.form.getRawValue();
    const fields: MosqueFields = {
      name: value.name.trim(),
      description: value.description.trim() || null,
      address: value.address.trim() || null,
      phoneNumber: value.phoneNumber.trim() || null,
    };
    const base = this.record();
    if (!base) {
      if (!this.isSuper()) return;
      this.write.run(
        () => this.api.create({ ...fields, isActive: value.isActive }),
        (created) => {
          this.ready.set(false);
          void this.router.navigate(['/mosques', created.id]);
        },
      );
      return;
    }
    const patch: Partial<MosqueFields> & { version: number } = { version: base.version };
    if (fields.name !== base.name) patch.name = fields.name;
    for (const key of ['description', 'address', 'phoneNumber'] as const)
      if (fields[key] !== base[key]) patch[key] = fields[key];
    this.write.run(
      () => this.api.patch(base.id, patch),
      (saved) => this.accept(saved),
    );
  }
  setActive() {
    const base = this.record();
    if (!base || !this.isSuper()) return;
    this.write.run(
      () => this.api.setActive(base.id, base.version, !base.isActive),
      () => {
        this.reload();
      },
    );
  }
  private accept(value: MosqueDetails) {
    this.record.set(value);
    this.form.reset({
      ...value,
      description: value.description ?? '',
      address: value.address ?? '',
      phoneNumber: value.phoneNumber ?? '',
    });
    this.loading.set(false);
    this.ready.set(true);
    if (this.context.selected()?.id === value.id) {
      const owner = this.context.accountKey();
      if (owner) this.context.select(value, owner);
    }
  }
}
