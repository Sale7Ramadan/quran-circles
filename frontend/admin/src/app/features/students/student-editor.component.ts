import { StudentNavigationComponent } from '../../shared/student-navigation.component';
import { Component, computed, inject, linkedSignal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BehaviorSubject, EMPTY, catchError, forkJoin, map, of, switchMap, tap } from 'rxjs';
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
import { EducationLevelsApiService } from '../education-levels/education-levels.api';
import { EducationLevel } from '../education-levels/education-levels.models';
import { CirclesApiService } from '../circles/circles.api';
import { Circle } from '../circles/circles.models';
import { StudentsApiService } from './students.api';
import { PatchStudent, Student, StudentFields } from './students.models';

type StudentAction = 'toggle' | 'reset-password' | 'end' | 'reactivate';

const syrianGovernorates = [
  'الرقة',
  'الحسكة',
  'دير الزور',
  'حلب',
  'إدلب',
  'حماة',
  'حمص',
  'اللاذقية',
  'طرطوس',
  'دمشق',
  'ريف دمشق',
  'درعا',
  'السويداء',
  'القنيطرة',
];

function isSyria(country: string): boolean {
  return ['سوريا', 'سورية', 'syria'].includes(country.trim().toLowerCase());
}

@Component({
  selector: 'app-student-editor',
  imports: [
    StudentNavigationComponent,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    DialogModule,
    RequestFeedbackComponent,
    FormFeedbackDirective,
    FieldIssueComponent,
  ],
  templateUrl: './student-editor.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class StudentEditorComponent {
  readonly passwordHint = passwordHint;
  readonly userNameHint = userNameHint;
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(StudentsApiService);
  private readonly circles = inject(CirclesApiService);
  private readonly educationApi = inject(EducationLevelsApiService);
  private readonly auth = inject(AuthService);
  private readonly context = inject(MosqueContextService);
  readonly mosque = this.context.selected;
  readonly currentYear = new Date().getUTCFullYear();
  readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('id'))), {
    initialValue: this.route.snapshot.paramMap.get('id'),
  });
  readonly circleId = toSignal(
    this.route.queryParamMap?.pipe(map((p) => p.get('circleId'))) ?? of(null),
    {
      initialValue: this.route.snapshot.queryParamMap?.get('circleId') ?? null,
    },
  );
  readonly scope = computed(() => {
    const account = this.context.accountKey(),
      mosque = this.mosque();
    return account && mosque
      ? `${account}:${this.auth.user()?.role}:${mosque.id}:${this.id() ?? this.circleId() ?? 'new'}`
      : null;
  });
  readonly record = linkedSignal(() => {
    this.scope();
    return null as Student | null;
  });
  readonly targetCircle = linkedSignal(() => {
    this.scope();
    return null as Circle | null;
  });
  readonly ready = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly loading = linkedSignal(() => {
    this.scope();
    return false;
  });
  readonly educationLevels = linkedSignal(() => {
    this.scope();
    return [] as EducationLevel[];
  });
  readonly educationChoices = computed(() =>
    this.educationLevels().filter(
      (level) => level.isActive || level.id === this.record()?.educationLevelId,
    ),
  );
  readonly canManage = computed(
    () =>
      !!this.scope() &&
      this.ready() &&
      (!this.id() || this.auth.user()?.role === 'SuperAdmin' || this.record()?.status === 1) &&
      (!!this.id() || !this.circleId() || this.targetCircle()?.isActive === true),
  );
  readonly action = linkedSignal(() => {
    this.scope();
    return null as StudentAction | null;
  });
  readonly write = new WriteOperation(
    this.scope,
    () => this.ready(),
    () => {
      this.record.set(null);
      this.educationLevels.set([]);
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
    fatherName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)],
    }),
    motherName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)],
    }),
    userName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^[A-Za-z0-9._-]{3,50}$/)],
    }),
    phoneNumber: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(20)] }),
    country: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    governorate: new FormControl('', { nonNullable: true }),
    birthYear: new FormControl<number | null>(null, {
      validators: [
        Validators.required,
        Validators.min(1900),
        Validators.max(this.currentYear),
        Validators.pattern(/^\d+$/),
      ],
    }),
    educationLevelId: new FormControl<number | null>(null, {
      validators: [Validators.required, Validators.min(1), Validators.pattern(/^\d+$/)],
    }),
    gender: new FormControl<1 | 2 | null>(null),
    password: new FormControl('', { nonNullable: true }),
  });
  readonly governorates = syrianGovernorates;
  private readonly country = toSignal(this.form.controls.country.valueChanges, {
    initialValue: '',
  });
  readonly showGovernorate = computed(() => isSyria(this.country()));
  private readonly governoratePreferenceKey = computed(() => {
    const user = this.auth.user();
    const mosque = this.mosque();
    return user && mosque
      ? 'quran-circles:student-governorate:' + user.userId + ':' + mosque.id
      : null;
  });
  readonly password = new FormControl('', {
    nonNullable: true,
    validators: newPasswordValidators,
  });
  private readonly reloads = new BehaviorSubject(0);
  constructor() {
    toObservable(this.scope)
      .pipe(
        switchMap((owner) => {
          this.form.reset();
          this.password.reset();
          this.record.set(null);
          this.targetCircle.set(null);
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
              this.targetCircle.set(null);
              this.educationLevels.set([]);
              this.action.set(null);
              this.password.reset();
              this.loading.set(true);
              const id = this.id();
              const circleId = !id ? this.circleId() : null;
              return forkJoin({
                student: id ? this.api.get(mosqueId, id) : of(null),
                levels: this.educationApi.list(null),
                circle: circleId ? this.circles.get(mosqueId, circleId) : of(null),
              }).pipe(
                tap(({ student, levels, circle }) => {
                  if (owner !== this.scope()) return;
                  this.educationLevels.set(levels);
                  this.targetCircle.set(circle);
                  this.accept(student);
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
    if (
      this.scope() &&
      (this.id() || !this.ready()) &&
      !this.write.status().busy &&
      !(this.write.status().failure?.status === 429 && this.write.status().blocked)
    )
      this.reloads.next(this.reloads.value + 1);
  }
  save() {
    this.form.markAllAsTouched();
    const mosqueId = this.mosque()?.id;
    if (this.form.invalid || !this.canManage() || !mosqueId) return;
    const value = this.form.getRawValue(),
      base = this.record();
    const levelId = value.educationLevelId!;
    if (
      levelId !== base?.educationLevelId &&
      !this.educationLevels().some((level) => level.id === levelId && level.isActive)
    ) {
      this.form.controls.educationLevelId.setErrors({ unavailable: true });
      return;
    }
    const fields: StudentFields = {
      fullName: value.fullName.trim(),
      fatherName: value.fatherName.trim(),
      motherName: value.motherName.trim(),
      userName: value.userName,
      phoneNumber: value.phoneNumber.trim() || null,
      country: value.country.trim() || null,
      governorate: isSyria(value.country) ? value.governorate || null : null,
      birthYear: value.birthYear!,
      educationLevelId: levelId,
    };
    if (!this.id()) {
      this.write.run(
        () => {
          this.form.controls.password.reset();
          return this.api.create(mosqueId, {
            ...fields,
            gender: this.targetCircle()?.gender ?? value.gender!,
            ...(this.targetCircle() ? { circleId: this.targetCircle()!.id } : {}),
            password: value.password,
          });
        },
        (created) => {
          if (created.country && isSyria(created.country))
            this.rememberGovernorate(created.governorate);
          this.ready.set(false);
          const circle = this.targetCircle();
          void this.router.navigate(
            circle ? ['/circles', circle.id, 'students'] : ['/students', created.id],
          );
        },
      );
      return;
    }
    if (!base) return;
    const patch: PatchStudent = { version: base.version };
    if (fields.fullName !== base.fullName) patch.fullName = fields.fullName;
    if (fields.fatherName !== base.fatherName) patch.fatherName = fields.fatherName;
    if (fields.motherName !== base.motherName) patch.motherName = fields.motherName;
    if (fields.birthYear !== base.birthYear) patch.birthYear = fields.birthYear;
    if (fields.country !== base.country) patch.country = fields.country;
    if (fields.governorate !== base.governorate) patch.governorate = fields.governorate;
    if (fields.educationLevelId !== base.educationLevelId)
      patch.educationLevelId = fields.educationLevelId;
    if (fields.userName !== base.userName) patch.userName = fields.userName;
    if (fields.phoneNumber !== base.phoneNumber) patch.phoneNumber = fields.phoneNumber;
    this.write.run(
      () => this.api.patch(mosqueId, base.id, patch),
      (saved) => this.accept(saved),
    );
  }
  requestAction(action: StudentAction) {
    if (this.write.status().busy || this.write.status().blocked || !this.allowedAction(action))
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
    if (!base || !action || !mosqueId || !this.allowedAction(action)) return;
    if (action === 'reset-password' && this.password.invalid) return;
    if (action === 'reactivate') {
      this.write.run(
        () => {
          this.action.set(null);
          return this.api.reactivate(mosqueId, base.id, base.membershipId);
        },
        (saved) => this.accept(saved),
      );
      return;
    }
    this.write.run(
      () => {
        this.action.set(null);
        if (action === 'end') return this.api.end(mosqueId, base.id, base.membershipId);
        if (action === 'toggle') return this.api.setActive(base.userId, !base.isActive);
        const password = this.password.value;
        this.password.reset();
        return this.api.resetPassword(base.userId, password);
      },
      () => this.reload(),
    );
  }
  private allowedAction(action: StudentAction) {
    const base = this.record();
    if (!this.scope() || !this.ready() || !base) return false;
    if (action === 'end') return base.status === 1;
    if (action === 'reactivate') return base.status === 2 && base.isActive;
    return this.canManage();
  }
  private defaultGovernorate(): string {
    const key = this.governoratePreferenceKey();
    try {
      const saved = key ? globalThis.localStorage?.getItem(key) : null;
      if (saved === '' || (saved && syrianGovernorates.includes(saved))) return saved;
    } catch {
      // The form also works with browser storage disabled.
    }
    return 'الرقة';
  }

  private rememberGovernorate(governorate: string | null): void {
    const key = this.governoratePreferenceKey();
    if (!key) return;
    try {
      globalThis.localStorage?.setItem(key, governorate ?? '');
    } catch {
      // Saving the student does not depend on browser storage.
    }
  }

  private accept(value: Student | null) {
    this.record.set(value);
    this.form.reset({
      fullName: value?.fullName ?? '',
      fatherName: value?.fatherName ?? '',
      motherName: value?.motherName ?? '',
      userName: value?.userName ?? '',
      phoneNumber: value?.phoneNumber ?? '',
      country: value ? (value.country ?? '') : 'سوريا',
      governorate: value ? (value.governorate ?? '') : this.defaultGovernorate(),
      birthYear: value?.birthYear ?? null,
      educationLevelId: value?.educationLevelId ?? null,
      gender: value?.gender ?? this.targetCircle()?.gender ?? null,
      password: '',
    });
    this.password.reset();
    this.action.set(null);
    this.loading.set(false);
    this.ready.set(true);
  }
}
