import { StudentNavigationComponent } from '../../shared/student-navigation.component';
import { InputTextModule } from 'primeng/inputtext';
import { Component, inject, linkedSignal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { catchError, forkJoin, map, of, throwError } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import { ScopedRead, mosqueScope } from '../../shared/scoped-read';
import { WriteOperation } from '../../shared/write-operation';
import { ConfirmActionComponent } from '../../shared/confirm-action.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import {
  PagedPickerComponent,
  PickerLoader,
  PickerOption,
  PickerSelection,
  currentPick,
} from '../../shared/paged-picker.component';
import { StudentsApiService } from '../students/students.api';
import { GuardiansApiService } from './guardians.api';

@Component({
  selector: 'app-student-guardian',
  imports: [
    StudentNavigationComponent,
    InputTextModule,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    PagedPickerComponent,
    ConfirmActionComponent,
    RequestFeedbackComponent,
  ],
  template: `
    <div class="heading">
      <div class="heading-copy">
        <p class="eyebrow">ملف الطالب</p>
        <h1>ولي أمر الطالب</h1>
        <p>ربط ولي الأمر بالطالب وإدارة وصوله.</p>
      </div>
      <a [routerLink]="['/students', id()]">بيانات الطالب</a>
    </div>
    <app-student-navigation [studentId]="id()" />
    @if (!owner()) {
      <p>اختر جامعاً أولاً.</p>
      <a routerLink="/mosques">اختيار الجامع</a>
    } @else {
      <app-request-feedback [failure]="read.failure()" /><app-request-feedback
        [failure]="write.status().failure"
        [notice]="write.status().notice"
      />
      <p-button
        label="إعادة تحميل الربط"
        severity="secondary"
        [outlined]="true"
        [disabled]="
          read.loading() ||
          read.blocked() ||
          write.status().busy ||
          (write.status().failure?.status === 429 && write.status().blocked)
        "
        (onClick)="read.reload()"
      />
      @if (read.value(); as data) {
        <section class="panel">
          <h2>{{ data.student.fullName }}</h2>
          @if (data.link; as link) {
            <p>
              {{ link.guardian.fullName }} —
              {{ link.guardian.isActive ? 'حساب فعال' : 'حساب موقوف' }}
            </p>
            <a [routerLink]="['/guardians', link.guardian.id]">بيانات الولي</a
            ><p-button
              label="فك الربط الحالي"
              severity="danger"
              [disabled]="write.status().busy || write.status().blocked"
              (onClick)="ask()"
            />
          } @else {
            <p>ما في ولي أمر مربوط بهالطالب حالياً.</p>
            @if (data.student.status === 1) {
              <form [formGroup]="form" (ngSubmit)="link()">
                <fieldset [disabled]="write.status().busy || write.status().blocked">
                  <div class="actions">
                    <app-paged-picker
                      label="ولي الأمر"
                      triggerLabel="ابحث عن ولي أمر"
                      searchLabel="الاسم أو اسم المستخدم"
                      [primary]="true"
                      [scope]="owner()"
                      [load]="guardianSource"
                      [value]="guardian()"
                      (selected)="selectGuardian($event)"
                    />
                    <a
                      class="workflow-action"
                      [routerLink]="['/guardians', 'new']"
                      [queryParams]="{ studentId: id() }"
                    >
                      إنشاء حساب ولي أمر وربطه
                    </a>
                  </div>
                  <details>
                    <summary>الربط باسم المستخدم</summary>
                    <label
                      >اسم المستخدم لولي الأمر
                      <input pInputText formControlName="userName" maxlength="50" dir="ltr" />
                    </label>
                  </details>
                  <label class="confirm"
                    ><input type="checkbox" formControlName="relationshipConfirmed" />تأكدت من هوية
                    الولي وعلاقته بالطالب.</label
                  >
                  @if (form.touched && form.invalid) {
                    <p class="error">اختر ولي الأمر وأكّد علاقته بالطالب.</p>
                  }
                  <p-button
                    type="submit"
                    label="ربط حساب ولي موجود"
                    [disabled]="form.invalid || write.status().busy || write.status().blocked"
                  />
                </fieldset>
              </form>
            } @else {
              <p>تستلزم إضافة ربط جديد عضوية طالب فعالة.</p>
            }
          }
        </section>
      }
      <app-confirm-action
        [open]="confirming()"
        message="فك ربط الولي الحالي؟ سينتهي وصوله للطالب وتحفظ فترة الربط والتاريخ."
        [disabled]="write.status().busy || write.status().blocked"
        (confirmed)="end()"
        (cancelled)="confirming.set(false)"
      />
    }
  `,
  styleUrl: '../../shared/admin-pages.scss',
})
export class StudentGuardianComponent {
  private readonly route = inject(ActivatedRoute);
  readonly context = inject(MosqueContextService);
  private readonly api = inject(GuardiansApiService);
  private readonly students = inject(StudentsApiService);
  readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('id')!)), {
    initialValue: this.route.snapshot.paramMap.get('id')!,
  });
  readonly owner = mosqueScope(() => this.id());
  readonly confirming = linkedSignal(() => {
    this.owner();
    return false;
  });
  readonly guardian = linkedSignal(() => {
    this.owner();
    return null as PickerOption | null;
  });
  readonly guardianSource: PickerLoader = (search, page, pageSize) =>
    this.api
      .list(this.context.selected()!.id, {
        search,
        page,
        pageSize,
        isActive: true,
        sortBy: 'fullName',
        sortDirection: 'asc',
      })
      .pipe(
        map((result) => ({
          ...result,
          items: result.items.map((guardian) => ({
            id: guardian.userName,
            label: guardian.fullName + ' · ' + guardian.userName,
          })),
        })),
      );
  selectGuardian(selection: PickerSelection) {
    if (!currentPick(selection, this.owner())) return;
    this.guardian.set(selection);
    this.form.controls.userName.setValue(selection.id);
  }
  readonly form = new FormGroup({
    userName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^[A-Za-z0-9._-]{3,50}$/)],
    }),
    relationshipConfirmed: new FormControl(false, {
      nonNullable: true,
      validators: [Validators.requiredTrue],
    }),
  });
  readonly read = new ScopedRead(
    this.owner,
    () =>
      forkJoin({
        student: this.students.get(this.context.selected()!.id, this.id()),
        link: this.api
          .current(this.context.selected()!.id, this.id())
          .pipe(
            catchError((error: unknown) =>
              error instanceof HttpErrorResponse && error.status === 404
                ? of(null)
                : throwError(() => error),
            ),
          ),
      }),
    () => {
      this.guardian.set(null);
      this.form.reset();
      this.confirming.set(false);
      this.write.reset(true);
    },
    () => {
      this.guardian.set(null);
      this.form.reset();
      this.confirming.set(false);
      this.write.reset();
    },
    () => this.form.reset(),
  );
  readonly write = new WriteOperation(
    this.owner,
    () => !!this.read.value() && !this.read.loading(),
    () => {
      this.read.value.set(null);
      this.guardian.set(null);
      this.form.reset();
    },
  );
  link() {
    this.form.markAllAsTouched();
    const data = this.read.value();
    if (this.form.invalid || !data || data.link || data.student.status !== 1) return;
    const v = this.form.getRawValue();
    this.write.run(
      () =>
        this.api.link(this.context.selected()!.id, this.id(), v.userName, v.relationshipConfirmed),
      () => this.read.reload(),
    );
  }
  ask() {
    if (this.read.value()?.link && !this.write.status().busy && !this.write.status().blocked)
      this.confirming.set(true);
  }
  end() {
    const link = this.read.value()?.link;
    if (!link || !this.confirming()) return;
    this.write.run(
      () => {
        this.confirming.set(false);
        return this.api.end(this.context.selected()!.id, this.id(), link.id);
      },
      () => this.read.reload(),
    );
  }
}
