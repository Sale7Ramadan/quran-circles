import { InputTextModule } from 'primeng/inputtext';
import { Component, computed, inject, linkedSignal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { map, of } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import { ScopedRead, PageChange, mosqueScope, validPage } from '../../shared/scoped-read';
import { WriteOperation } from '../../shared/write-operation';
import { newPasswordValidators, passwordHint, userNameHint } from '../../shared/account-form-rules';
import { FormFeedbackDirective } from '../../shared/form-feedback.directive';
import { FieldIssueComponent } from '../../shared/field-issue.component';
import {
  PagedPickerComponent,
  PickerLoader,
  PickerOption,
  currentPick,
} from '../../shared/paged-picker.component';
import { ConfirmActionComponent } from '../../shared/confirm-action.component';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { Student } from '../students/students.models';
import { StudentsApiService } from '../students/students.api';
import { GuardiansApiService } from './guardians.api';
import { Guardian, GuardianFields, GuardianChild } from './guardians.models';
@Component({
  selector: 'app-guardian-editor',
  imports: [
    InputTextModule,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    PagedPickerComponent,
    ConfirmActionComponent,
    PageControlsComponent,
    RequestFeedbackComponent,
    FormFeedbackDirective,
    FieldIssueComponent,
  ],
  templateUrl: './guardian-editor.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class GuardianEditorComponent {
  readonly passwordHint = passwordHint;
  readonly userNameHint = userNameHint;
  readonly currentPick = currentPick;
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(GuardiansApiService);
  private readonly students = inject(StudentsApiService);
  readonly context = inject(MosqueContextService);
  readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('id'))), {
    initialValue: this.route.snapshot.paramMap.get('id'),
  });
  readonly firstStudentId = toSignal(
    this.route.queryParamMap?.pipe(map((p) => p.get('studentId'))) ?? of(null),
    {
      initialValue: this.route.snapshot.queryParamMap?.get('studentId') ?? null,
    },
  );
  readonly owner = mosqueScope(() => this.id() ?? this.firstStudentId() ?? 'new');
  readonly student = linkedSignal(() => {
    this.owner();
    return null as PickerOption | null;
  });
  readonly action = linkedSignal(() => {
    this.owner();
    return null as 'toggle' | 'password' | GuardianChild | null;
  });
  readonly childPage = linkedSignal(() => {
    this.owner();
    return { page: 1, pageSize: 30 };
  });
  readonly form = new FormGroup({
    fullName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(200)],
    }),
    userName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^[A-Za-z0-9._-]{3,50}$/)],
    }),
    phoneNumber: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(20)],
    }),
    password: new FormControl('', { nonNullable: true }),
    relationshipConfirmed: new FormControl(false, { nonNullable: true }),
  });
  readonly password = new FormControl('', {
    nonNullable: true,
    validators: newPasswordValidators,
  });
  readonly read = new ScopedRead<{ guardian: Guardian | null; firstStudent: Student | null }>(
    this.owner,
    () =>
      this.id()
        ? this.api
            .get(this.context.selected()!.id, this.id()!)
            .pipe(map((guardian) => ({ guardian, firstStudent: null })))
        : this.firstStudentId()
          ? this.students
              .get(this.context.selected()!.id, this.firstStudentId()!)
              .pipe(map((firstStudent) => ({ guardian: null, firstStudent })))
          : of({ guardian: null, firstStudent: null }),
    (value) => {
      if (value.firstStudent) {
        this.student.set(
          value.firstStudent.status === 1
            ? { id: value.firstStudent.id, label: value.firstStudent.fullName }
            : null,
        );
      }
      this.form.reset({
        fullName: value.guardian?.fullName ?? '',
        userName: value.guardian?.userName ?? '',
        phoneNumber: value.guardian?.phoneNumber ?? '',
        password: '',
        relationshipConfirmed: false,
      });
      this.write.reset(true);
      this.password.reset();
      this.action.set(null);
    },
    () => {
      this.form.reset();
      this.password.reset();
      this.write.reset();
      this.form.controls.password.setValidators(this.id() ? [] : newPasswordValidators);
      this.form.controls.relationshipConfirmed.setValidators(
        this.id() ? [] : [Validators.requiredTrue],
      );
      this.form.controls.password.updateValueAndValidity();
      this.form.controls.relationshipConfirmed.updateValueAndValidity();
    },
    () => {
      this.form.reset();
      this.password.reset();
    },
  );
  readonly childOwner = computed(() => (this.owner() && this.id() ? this.owner() : null));
  readonly children = new ScopedRead(this.childOwner, () =>
    this.api.children(
      this.context.selected()!.id,
      this.id()!,
      this.childPage().page,
      this.childPage().pageSize,
    ),
  );
  readonly write = new WriteOperation(
    this.owner,
    () => !!this.read.value() && !this.read.loading(),
    () => {
      this.form.reset();
      this.password.reset();
      this.read.value.set(null);
      this.children.value.set(null);
    },
  );
  readonly studentSource: PickerLoader = (search, page, pageSize) =>
    this.students
      .list(this.context.selected()!.id, {
        page,
        pageSize,
        search,
        isActive: null,
        status: 1,
        gender: null,
        educationLevelId: null,
        country: '',
        sortBy: 'fullName',
        sortDirection: 'asc',
      })
      .pipe(map((p) => ({ ...p, items: p.items.map((s) => ({ id: s.id, label: s.fullName })) })));
  reload() {
    if (
      (this.id() || !this.read.value()) &&
      !this.write.status().busy &&
      !(this.write.status().failure?.status === 429 && this.write.status().blocked)
    ) {
      this.read.reload();
      this.children.reload();
    }
  }
  save() {
    this.form.markAllAsTouched();
    if (this.form.invalid || !this.read.value()) return;
    const v = this.form.getRawValue(),
      base = this.read.value()?.guardian,
      m = this.context.selected()!.id;
    if (!this.id()) {
      if (!this.student()) return;
      this.write.run(
        () => {
          this.form.controls.password.reset();
          return this.api.create(m, {
            fullName: v.fullName.trim(),
            userName: v.userName,
            phoneNumber: v.phoneNumber.trim(),
            password: v.password,
            studentId: this.student()!.id,
            relationshipConfirmed: v.relationshipConfirmed,
          });
        },
        (created) => {
          this.read.value.set(null);
          const studentId = this.firstStudentId();
          void this.router.navigate(
            studentId ? ['/students', studentId, 'guardian'] : ['/guardians', created.guardian.id],
          );
        },
      );
      return;
    }
    if (!base) return;
    const patch: Partial<GuardianFields> & { version: string | null } = { version: base.version };
    if (v.fullName.trim() !== base.fullName) patch.fullName = v.fullName.trim();
    if (v.userName !== base.userName) patch.userName = v.userName;
    if (v.phoneNumber.trim() !== base.phoneNumber) patch.phoneNumber = v.phoneNumber.trim();
    this.write.run(
      () => this.api.patch(m, base.id, patch),
      () => this.read.reload(),
    );
  }
  request(action: 'toggle' | 'password' | GuardianChild) {
    if (!this.read.value()?.guardian || this.write.status().busy || this.write.status().blocked)
      return;
    if (action === 'password') {
      this.password.markAsTouched();
      if (this.password.invalid) return;
    }
    if (
      typeof action === 'object' &&
      !this.children.value()?.items.some((c) => c.linkId === action.linkId)
    )
      return;
    this.action.set(action);
  }
  confirm() {
    const a = this.action(),
      g = this.read.value()?.guardian,
      m = this.context.selected()?.id;
    if (!a || !g || !m) return;
    if (a === 'password' && this.password.invalid) return;
    this.write.run(
      () => {
        this.action.set(null);
        if (typeof a === 'object') return this.api.end(m, a.id, a.linkId);
        if (a === 'toggle') return this.api.setActive(g.userId, !g.isActive);
        const password = this.password.value;
        this.password.reset();
        return this.api.resetPassword(g.userId, password);
      },
      () => {
        this.read.reload();
        this.children.reload();
      },
    );
  }
  message() {
    const a = this.action(),
      name = this.read.value()?.guardian?.fullName ?? '';
    return typeof a === 'object' && a
      ? `فك ربط «${a.fullName}» عن «${name}»؟ ينتهي وصول الولي لهذا الطالب وتحفظ فترة الربط.`
      : a === 'password'
        ? `إعادة كلمة مرور «${name}» وإلغاء جلساته؟`
        : `تغيير حالة حساب «${name}»؟ الإيقاف يلغي الجلسات.`;
  }
  page(value: PageChange) {
    if (validPage(value) && !this.children.blocked()) {
      this.childPage.set(value);
      this.children.reload();
    }
  }
}
