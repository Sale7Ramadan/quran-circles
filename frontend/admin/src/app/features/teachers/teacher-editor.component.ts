import { ImagePickerComponent } from '../../shared/image-picker/image-picker.component';
import { ImageChange, saveWithImage } from '../../shared/image-picker/image-change';
import { Component, computed, inject, linkedSignal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BehaviorSubject, Observable, of, EMPTY, catchError, map, switchMap, tap } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { DialogModule } from 'primeng/dialog';
import { AuthService } from '../../core/auth/auth.service';
import { MosqueContextService } from '../../core/mosque-context.service';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { WriteOperation } from '../../shared/write-operation';
import { newPasswordValidators, passwordHint, userNameHint } from '../../shared/account-form-rules';
import { FormFeedbackDirective } from '../../shared/form-feedback.directive';
import { FieldIssueComponent } from '../../shared/field-issue.component';
import { TeachersApiService } from './teachers.api';
import { PatchTeacher, Teacher } from './teachers.models';

@Component({
  selector: 'app-teacher-editor',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    DialogModule,
    RequestFeedbackComponent,
    FormFeedbackDirective,
    FieldIssueComponent,
    ImagePickerComponent,
  ],
  templateUrl: './teacher-editor.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class TeacherEditorComponent {
  readonly passwordHint = passwordHint;
  readonly userNameHint = userNameHint;
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(TeachersApiService);
  private readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  readonly mosque = this.context.selected;
  readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('id'))), {
    initialValue: this.route.snapshot.paramMap.get('id'),
  });
  readonly scope = computed(() => {
    const owner = this.context.accountKey(),
      mosque = this.mosque();
    return owner && mosque
      ? `${owner}:${this.auth.user()?.role}:${mosque.id}:${this.id() ?? 'new'}`
      : null;
  });
  readonly record = linkedSignal(() => {
    this.scope();
    return null as Teacher | null;
  });
  readonly imageChange = linkedSignal<ImageChange>(() => {
    this.scope();
    return null;
  });
  readonly currentImage = computed(() => {
    const item = this.record();
    const mosqueId = this.mosque()?.id;
    return mosqueId && item?.hasPhoto ? this.api.photo(mosqueId, item.id) : null;
  });
  private readonly arrivalScope = this.scope();
  private readonly arrival = this.router.currentNavigation?.()?.extras.info as
    { imageIssue?: string } | undefined;
  readonly imageIssue = linkedSignal(() =>
    this.scope() === this.arrivalScope ? (this.arrival?.imageIssue ?? '') : '',
  );
  readonly ready = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly loading = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly action = linkedSignal(() => {
    this.scope();
    return null as 'toggle' | 'reset-password' | 'end' | null;
  });
  readonly write = new WriteOperation(
    this.scope,
    () => this.ready(),
    () => {
      this.record.set(null);
      this.ready.set(false);
      this.action.set(null);
      this.form.reset();
      this.password.reset();
    },
  );
  readonly form = new FormGroup({
    fullName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(200)],
    }),
    userName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^[A-Za-z0-9._-]{3,50}$/)],
    }),
    phoneNumber: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
    gender: new FormControl<1 | 2 | null>(null),
    password: new FormControl('', { nonNullable: true }),
  });
  readonly password = new FormControl('', {
    nonNullable: true,
    validators: newPasswordValidators,
  });
  private readonly reloads = new BehaviorSubject(0);
  readonly selectedGender = toSignal(this.form.controls.gender.valueChanges);
  constructor() {
    toObservable(this.scope)
      .pipe(
        switchMap((owner) => {
          this.form.reset({
            fullName: '',
            userName: '',
            phoneNumber: '',
            gender: null,
            password: '',
          });
          this.password.reset();
          this.record.set(null);
          this.action.set(null);
          this.write.reset();
          this.form.controls.password.setValidators(this.id() ? [] : newPasswordValidators);
          this.form.controls.gender.setValidators(
            this.id() ? [] : [Validators.required, Validators.pattern(/^[12]$/)],
          );
          this.form.controls.password.updateValueAndValidity();
          this.form.controls.gender.updateValueAndValidity();
          const mosqueId = this.mosque()?.id;
          if (!owner || !mosqueId) return EMPTY;
          return this.reloads.pipe(
            switchMap(() => {
              this.ready.set(false);
              this.record.set(null);
              this.action.set(null);
              this.password.reset();
              const id = this.id();
              if (!id) {
                this.ready.set(true);
                return EMPTY;
              }
              this.loading.set(true);
              return this.api.get(mosqueId, id).pipe(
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
      this.id() &&
      this.scope() &&
      !this.write.status().busy &&
      !(this.write.status().failure?.status === 429 && this.write.status().blocked)
    ) {
      this.imageIssue.set('');
      this.imageChange.set(null);
      this.reloads.next(this.reloads.value + 1);
    }
  }
  save() {
    this.form.markAllAsTouched();
    const mosqueId = this.mosque()?.id;
    if (this.form.invalid || !this.ready() || !mosqueId) return;
    const value = this.form.getRawValue(),
      base = this.record();
    if (!this.id()) {
      this.saveRecord(
        () => {
          this.form.controls.password.reset();
          return this.api.create(mosqueId, {
            userName: value.userName,
            fullName: value.fullName.trim(),
            gender: value.gender!,
            phoneNumber: value.phoneNumber.trim() || null,
            password: value.password,
          });
        },
        true,
        mosqueId,
      );
      return;
    }
    if (!base) return;
    const patch: PatchTeacher = { version: base.version };
    if (value.fullName.trim() !== base.fullName) patch.fullName = value.fullName.trim();
    if (value.userName !== base.userName) patch.userName = value.userName;
    const phone = value.phoneNumber.trim() || null;
    if (phone !== base.phoneNumber) patch.phoneNumber = phone;
    this.saveRecord(
      () =>
        this.imageChange() && Object.keys(patch).length === 1
          ? of(base)
          : this.api.patch(mosqueId, base.id, patch),
      false,
      mosqueId,
    );
  }
  requestAction(action: 'toggle' | 'reset-password' | 'end') {
    if (!this.ready() || !this.record() || this.write.status().busy || this.write.status().blocked)
      return;
    if (action === 'reset-password') {
      this.password.markAsTouched();
      if (this.password.invalid) return;
    }
    this.action.set(action);
  }
  cancelAction() {
    if (!this.write.status().busy) this.action.set(null);
  }
  confirmAction() {
    const base = this.record(),
      action = this.action(),
      mosqueId = this.mosque()?.id;
    if (!base || !action || !mosqueId || !this.ready()) return;
    if (action === 'reset-password' && this.password.invalid) return;
    this.write.run(
      () => {
        this.action.set(null);
        if (action === 'end') return this.api.end(mosqueId, base.id, base.membershipId);
        if (action === 'toggle') return this.api.setActive(base.userId, !base.isActive);
        const password = this.password.value;
        this.password.reset();
        return this.api.resetPassword(base.userId, password);
      },
      () => {
        if (action === 'end') {
          this.record.set(null);
          this.ready.set(false);
          void this.router.navigate(['/teachers']);
        } else this.reload();
      },
    );
  }
  private saveRecord(save: () => Observable<Teacher>, creating: boolean, mosqueId: string) {
    const scope = this.scope();
    const change =
      (this.record()?.gender ?? this.form.controls.gender.value) === 1 ? this.imageChange() : null;
    this.imageIssue.set('');
    this.write.run(
      () =>
        saveWithImage(
          save(),
          change,
          () => this.scope() === scope,
          (record, pending) => this.api.changeImage(mosqueId, record, pending),
        ),
      ({ record, failure }) => {
        if (creating) {
          this.ready.set(false);
          void this.router.navigate(['/teachers', record.id], {
            info: failure ? { imageIssue: 'تم إنشاء حساب المعلم. ' + failure.message } : undefined,
          });
          return;
        }
        this.accept(record);
        if (failure) {
          this.write.report(failure.error, true, 'البيانات محفوظة. ' + failure.message);
        } else this.imageChange.set(null);
      },
    );
  }
  private accept(value: Teacher) {
    this.record.set(value);
    this.form.reset({
      fullName: value.fullName,
      userName: value.userName,
      phoneNumber: value.phoneNumber ?? '',
      gender: value.gender,
      password: '',
    });
    this.password.reset();
    this.action.set(null);
    this.loading.set(false);
    this.ready.set(true);
  }
}
