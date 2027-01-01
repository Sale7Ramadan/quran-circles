import { InputTextModule } from 'primeng/inputtext';
import { Component, computed, inject, linkedSignal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { forkJoin, map, of } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import { PageChange, ScopedRead, mosqueScope, validPage } from '../../shared/scoped-read';
import { WriteOperation } from '../../shared/write-operation';
import { FormFeedbackDirective } from '../../shared/form-feedback.directive';
import { FieldIssueComponent } from '../../shared/field-issue.component';
import { DamascusDatePipe } from '../../shared/damascus-date.pipe';
import {
  PagedPickerComponent,
  PickerLoader,
  PickerOption,
  currentPick,
} from '../../shared/paged-picker.component';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { ConfirmActionComponent } from '../../shared/confirm-action.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { CircleLevelsApiService } from '../circle-levels/circle-levels.api';
import { TeachersApiService } from '../teachers/teachers.api';
import { CirclesApiService } from './circles.api';
import { CircleFields, CircleSchedule } from './circles.models';
function displayInputTime(time: string) {
  return time.replace(/^(\d{2}:\d{2}):00(?:\.0+)?$/, '$1');
}
function timeSeconds(time: string) {
  const parts = time.split(':');
  return Number(parts[0]) * 3600 + Number(parts[1]) * 60 + Number(parts[2] ?? 0);
}
export function validSchedules(rows: CircleSchedule[]) {
  return (
    rows.length <= 7 &&
    new Set(rows.map((r) => r.dayOfWeek)).size === rows.length &&
    rows.every(
      (r) =>
        Number.isInteger(r.dayOfWeek) &&
        r.dayOfWeek >= 0 &&
        r.dayOfWeek <= 6 &&
        /^([01]\d|2[0-3]):[0-5]\d(:[0-5]\d(\.\d{1,6})?)?$/.test(r.startTime) &&
        /^([01]\d|2[0-3]):[0-5]\d(:[0-5]\d(\.\d{1,6})?)?$/.test(r.endTime) &&
        timeSeconds(r.startTime) < timeSeconds(r.endTime),
    )
  );
}
@Component({
  selector: 'app-circle-editor',
  imports: [
    InputTextModule,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    PagedPickerComponent,
    PageControlsComponent,
    ConfirmActionComponent,
    RequestFeedbackComponent,
    FormFeedbackDirective,
    FieldIssueComponent,
    DamascusDatePipe,
  ],
  templateUrl: './circle-editor.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class CircleEditorComponent {
  readonly currentPick = currentPick;
  readonly context = inject(MosqueContextService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(CirclesApiService);
  private readonly levelsApi = inject(CircleLevelsApiService);
  private readonly teachers = inject(TeachersApiService);
  readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('id'))), {
    initialValue: this.route.snapshot.paramMap.get('id'),
  });
  readonly owner = mosqueScope(() => this.id() ?? 'new');
  readonly teacher = linkedSignal(() => {
    this.owner();
    return null as PickerOption | null;
  });
  readonly action = linkedSignal(() => {
    this.owner();
    return null as 'toggle' | 'delete' | 'assign' | 'endTeacher' | 'schedules' | null;
  });
  readonly historyPage = linkedSignal(() => {
    this.owner();
    return { page: 1, pageSize: 30 };
  });
  readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(150)],
    }),
    description: new FormControl('', { nonNullable: true }),
    gender: new FormControl<1 | 2>(1, {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^[12]$/)],
    }),
    levelId: new FormControl('', { nonNullable: true }),
  });
  readonly scheduleRows = new FormArray<
    FormGroup<{
      dayOfWeek: FormControl<number>;
      startTime: FormControl<string>;
      endTime: FormControl<string>;
    }>
  >([]);
  readonly days = ['السبت', 'الأحد', 'الاثنين', 'الثلاثاء', 'الأربعاء', 'الخميس', 'الجمعة'];
  readonly validation = linkedSignal(() => {
    this.owner();
    return '';
  });
  readonly read = new ScopedRead(
    this.owner,
    () => {
      const m = this.context.selected()!.id,
        id = this.id();
      return forkJoin({
        circle: id ? this.api.get(m, id) : of(null),
        levels: this.levelsApi.list(m, null),
        assignment: id ? this.api.teacher(m, id) : of({ version: 0, teacher: null }),
        schedules: id ? this.api.schedules(m, id) : of({ version: 0, items: [] }),
      }).pipe(
        map((data) => {
          if (
            data.circle &&
            (data.assignment.version !== data.circle.version ||
              data.schedules.version !== data.circle.version)
          )
            throw new HttpErrorResponse({ status: 409, statusText: 'Read changed' });
          return data;
        }),
      );
    },
    (data) => {
      const c = data.circle;
      this.form.reset({
        name: c?.name ?? '',
        description: c?.description ?? '',
        gender: c?.gender ?? 1,
        levelId: c?.levelId ?? '',
      });
      this.scheduleRows.clear();
      for (const row of data.schedules.items) this.addSchedule(row);
      this.teacher.set(null);
      this.validation.set('');
      this.action.set(null);
      this.write.reset(true);
    },
    () => {
      this.form.reset();
      this.scheduleRows.clear();
      this.write.reset();
    },
    () => {
      this.form.reset();
      this.scheduleRows.clear();
    },
  );
  readonly historyOwner = computed(() => (this.owner() && this.id() ? this.owner() : null));
  readonly history = new ScopedRead(this.historyOwner, () =>
    this.api.teacherHistory(
      this.context.selected()!.id,
      this.id()!,
      this.historyPage().page,
      this.historyPage().pageSize,
    ),
  );
  readonly write = new WriteOperation(
    this.owner,
    () => !!this.read.value() && !this.read.loading(),
    () => {
      this.read.value.set(null);
      this.form.reset();
      this.scheduleRows.clear();
    },
  );
  readonly levels = computed(
    () =>
      this.read
        .value()
        ?.levels.filter((l) => l.isActive || l.id === this.read.value()?.circle?.levelId) ?? [],
  );
  readonly teacherSource: PickerLoader = (search, page, pageSize) =>
    this.teachers
      .list(this.context.selected()!.id, {
        page,
        pageSize,
        search,
        isActive: true,
        gender: this.read.value()?.circle?.gender ?? null,
        sortBy: 'fullName',
        sortDirection: 'asc',
      })
      .pipe(map((p) => ({ ...p, items: p.items.map((t) => ({ id: t.id, label: t.fullName })) })));
  reload() {
    if (
      (this.id() || !this.read.value()) &&
      !this.write.status().busy &&
      !(this.write.status().failure?.status === 429 && this.write.status().blocked)
    ) {
      this.read.reload();
      this.history.reload();
    }
  }
  save() {
    this.form.markAllAsTouched();
    const data = this.read.value();
    if (!data || this.form.invalid) return;
    const v = this.form.getRawValue(),
      m = this.context.selected()!.id,
      c = data.circle;
    const fields: CircleFields = {
      name: v.name.trim(),
      description: v.description.trim() || null,
      gender: v.gender,
      levelId: v.levelId || null,
    };
    if (
      fields.levelId &&
      fields.levelId !== c?.levelId &&
      !data.levels.some((l) => l.id === fields.levelId && l.isActive)
    ) {
      this.validation.set('اختر مستوى فعالاً أو احتفظ بالمستوى الحالي.');
      return;
    }
    if (!c) {
      this.write.run(
        () => this.api.create(m, fields),
        (created) => {
          this.read.value.set(null);
          void this.router.navigate(['/circles', created.id]);
        },
      );
      return;
    }
    const patch: Partial<CircleFields> & { version: number } = { version: c.version };
    if (fields.name !== c.name) patch.name = fields.name;
    if (fields.description !== c.description) patch.description = fields.description;
    if (fields.gender !== c.gender) patch.gender = fields.gender;
    if (fields.levelId !== c.levelId) patch.levelId = fields.levelId;
    this.write.run(
      () => this.api.patch(m, c.id, patch),
      () => this.read.reload(),
    );
  }
  addSchedule(value: CircleSchedule = { dayOfWeek: 0, startTime: '08:00', endTime: '09:00' }) {
    if (this.scheduleRows.length >= 7) return;
    this.scheduleRows.push(
      new FormGroup({
        dayOfWeek: new FormControl(value.dayOfWeek, { nonNullable: true }),
        startTime: new FormControl(displayInputTime(value.startTime), { nonNullable: true }),
        endTime: new FormControl(displayInputTime(value.endTime), { nonNullable: true }),
      }),
    );
  }
  scheduleStep(time: string) {
    return time.includes('.') ? 0.001 : time.length > 5 ? 1 : 60;
  }
  removeSchedule(index: number) {
    if (!this.write.status().busy && !this.write.status().blocked)
      this.scheduleRows.removeAt(index);
  }
  request(action: 'toggle' | 'delete' | 'assign' | 'endTeacher' | 'schedules') {
    if (!this.read.value()?.circle || this.write.status().busy || this.write.status().blocked)
      return;
    if (action === 'assign' && !this.teacher()) return;
    if (action === 'endTeacher' && !this.read.value()?.assignment.teacher) return;
    if (action === 'schedules' && !validSchedules(this.scheduleRows.getRawValue())) {
      this.validation.set('حدّد مواعيد صحيحة دون تكرار اليوم، والنهاية بعد البداية.');
      return;
    }
    this.action.set(action);
  }
  confirm() {
    const c = this.read.value()?.circle,
      a = this.action(),
      m = this.context.selected()?.id;
    if (!c || !a || !m) return;
    if (a === 'assign') {
      const teacher = this.teacher();
      if (!teacher) return;
      this.write.run(
        () => {
          this.action.set(null);
          return this.api.assign(m, c.id, c.version, teacher.id);
        },
        () => {
          this.read.reload();
          this.history.reload();
        },
      );
      return;
    }
    if (a === 'schedules') {
      const rows = this.scheduleRows.getRawValue();
      if (!validSchedules(rows)) return;
      this.write.run(
        () => {
          this.action.set(null);
          return this.api.replaceSchedules(
            m,
            c.id,
            c.version,
            rows.map((r) => ({
              ...r,
              startTime: r.startTime.length === 5 ? r.startTime + ':00' : r.startTime,
              endTime: r.endTime.length === 5 ? r.endTime + ':00' : r.endTime,
            })),
          );
        },
        () => this.read.reload(),
      );
      return;
    }
    this.write.run(
      () => {
        this.action.set(null);
        return a === 'delete'
          ? this.api.remove(m, c.id, c.version)
          : a === 'endTeacher'
            ? this.api.endTeacher(m, c.id, c.version)
            : this.api.setActive(m, c.id, c.version, !c.isActive);
      },
      () => {
        if (a === 'delete') {
          this.read.value.set(null);
          void this.router.navigate(['/circles']);
        } else {
          this.read.reload();
          this.history.reload();
        }
      },
    );
  }
  message() {
    const name = this.read.value()?.circle?.name ?? '',
      a = this.action();
    return a === 'delete'
      ? `حذف «${name}» نهائياً إذا كانت غير مستخدمة؟ الخادم يمنع حذف التاريخ.`
      : a === 'assign'
        ? `تعيين «${this.teacher()?.label}» في «${name}»؟ ينتهي التعيين السابق وتحفظ فترته، ولا تتفعل الحلقة تلقائياً.`
        : a === 'endTeacher'
          ? `إنهاء تعيين معلم «${name}» وإيقافها مع حفظ التاريخ؟`
          : a === 'schedules'
            ? `استبدال كامل مواعيد «${name}»؟ تفريغ الجدول يوقفها، وإعادة المواعيد لا تفعلها تلقائياً.`
            : `تغيير حالة «${name}»؟ التفعيل يتطلب معلماً فعالاً وموعداً واحداً على الأقل.`;
  }
  page(value: PageChange) {
    if (validPage(value) && !this.history.blocked()) {
      this.historyPage.set(value);
      this.history.reload();
    }
  }
}
