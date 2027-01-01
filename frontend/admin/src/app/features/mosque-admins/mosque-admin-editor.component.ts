import { Component, computed, inject, linkedSignal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BehaviorSubject, EMPTY, catchError, map, switchMap, tap } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { AuthService } from '../../core/auth/auth.service';
import { MosqueContextService } from '../../core/mosque-context.service';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { WriteOperation } from '../../shared/write-operation';
import { newPasswordValidators, passwordHint, userNameHint } from '../../shared/account-form-rules';
import { FormFeedbackDirective } from '../../shared/form-feedback.directive';
import { FieldIssueComponent } from '../../shared/field-issue.component';
import { MosqueAdminsApiService } from './mosque-admins.api';
import { MosqueAdmin } from './mosque-admins.models';

@Component({
  selector: 'app-mosque-admin-editor',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    RequestFeedbackComponent,
    FormFeedbackDirective,
    FieldIssueComponent,
  ],
  templateUrl: './mosque-admin-editor.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class MosqueAdminEditorComponent {
  readonly passwordHint = passwordHint;
  readonly userNameHint = userNameHint;
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(MosqueAdminsApiService);
  private readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('id'))), {
    initialValue: this.route.snapshot.paramMap.get('id'),
  });
  readonly scope = computed(() => {
    const owner = this.context.accountKey();
    return owner && this.auth.user()?.role === 'SuperAdmin'
      ? `${owner}:${this.id() ?? 'new'}`
      : null;
  });
  readonly record = linkedSignal(() => {
    this.scope();
    return null as MosqueAdmin | null;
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
      this.password.reset();
    },
  );
  private readonly reloads = new BehaviorSubject(0);
  readonly form = new FormGroup({
    userName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^[A-Za-z0-9._-]{3,50}$/)],
    }),
    phoneNumber: new FormControl('', { nonNullable: true }),
    password: new FormControl('', { nonNullable: true }),
  });
  readonly password = new FormControl('', {
    nonNullable: true,
    validators: newPasswordValidators,
  });
  constructor() {
    toObservable(this.scope)
      .pipe(
        switchMap((owner) => {
          this.form.reset({ userName: '', phoneNumber: '', password: '' });
          this.password.reset();
          this.record.set(null);
          this.write.reset();
          this.form.controls.password.setValidators(this.id() ? [] : newPasswordValidators);
          this.form.controls.password.updateValueAndValidity();
          if (!owner) return EMPTY;
          return this.reloads.pipe(
            switchMap(() => {
              this.ready.set(false);
              this.record.set(null);
              this.password.reset();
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
    const value = this.form.getRawValue(),
      base = this.record();
    if (!base) {
      this.write.run(
        () => {
          const body = {
            userName: value.userName,
            password: value.password,
            phoneNumber: value.phoneNumber.trim() || null,
          };
          this.form.controls.password.reset();
          return this.api.create(body);
        },
        (created) => {
          this.ready.set(false);
          void this.router.navigate(['/mosque-admins', created.id]);
        },
      );
      return;
    }
    const patch: { version: string | null; userName?: string; phoneNumber?: string | null } = {
      version: base.version,
    };
    if (value.userName !== base.userName) patch.userName = value.userName;
    const phone = value.phoneNumber.trim() || null;
    if (phone !== base.phoneNumber) patch.phoneNumber = phone;
    this.write.run(
      () => this.api.patch(base.id, patch),
      (saved) => this.accept(saved),
    );
  }
  setActive() {
    const base = this.record();
    if (base)
      this.write.run(
        () => this.api.setActive(base.id, !base.isActive),
        () => this.reload(),
      );
  }
  resetPassword() {
    const base = this.record();
    this.password.markAsTouched();
    if (!base || this.password.invalid) return;
    this.write.run(
      () => {
        const value = this.password.value;
        this.password.reset();
        return this.api.resetPassword(base.id, value);
      },
      () => this.reload(),
    );
  }
  private accept(value: MosqueAdmin) {
    this.record.set(value);
    this.form.reset({
      userName: value.userName,
      phoneNumber: value.phoneNumber ?? '',
      password: '',
    });
    this.password.reset();
    this.loading.set(false);
    this.ready.set(true);
  }
}
