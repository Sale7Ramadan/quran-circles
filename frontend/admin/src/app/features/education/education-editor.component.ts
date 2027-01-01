import { StudentNavigationComponent } from '../../shared/student-navigation.component';
import { InputTextModule } from 'primeng/inputtext';
import { Component, computed, inject, linkedSignal } from '@angular/core';
import { DamascusDatePipe } from '../../shared/damascus-date.pipe';
import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable, catchError, forkJoin, of, switchMap, throwError } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import { ScopedRead, mosqueScope } from '../../shared/scoped-read';
import { WriteOperation } from '../../shared/write-operation';
import { ConfirmActionComponent } from '../../shared/confirm-action.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { StudentsApiService } from '../students/students.api';
import { CirclesApiService } from '../circles/circles.api';
import { EnrollmentsApiService } from '../enrollments/enrollments.api';
import { EducationApiService } from './education.api';
import { EducationRecord, educationLabels, recitationRatings } from './education.models';
import { studyDay, validStudyDay } from '../../shared/study-date';
import { educationBody, kindValue, recordForm, validRange } from './education-form';
function visibleOrNull<T>(request: Observable<T>) {
  return request.pipe(
    catchError((error: unknown) =>
      error instanceof HttpErrorResponse && [403, 404].includes(error.status)
        ? of(null)
        : throwError(() => error),
    ),
  );
}

@Component({
  selector: 'app-education-editor',
  imports: [
    StudentNavigationComponent,
    InputTextModule,
    DamascusDatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    ConfirmActionComponent,
    RequestFeedbackComponent,
  ],
  templateUrl: './education-editor.component.html',
  styles: [
    `
      .rating-options {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(min(100%, 8.5rem), 1fr));
        gap: 0.65rem;
      }
      .rating-options label {
        display: flex;
        align-items: center;
        justify-content: center;
        gap: 0.45rem;
        border: 1px solid #9daea6;
        border-radius: 0.65rem;
        min-height: 3rem;
        padding: 0.45rem;
        cursor: pointer;
      }
      .rating-options label:has(:checked) {
        background: #124d40;
        color: white;
      }
      .rating-options label:focus-within {
        outline: 3px solid #b68c43;
        outline-offset: 2px;
      }
      .rating-options input {
        width: 1.1rem;
        min-height: 0;
        height: 1.1rem;
        accent-color: #124d40;
      }
      details p {
        white-space: pre-wrap;
        overflow-wrap: anywhere;
      }
    `,
  ],
  styleUrl: '../../shared/admin-pages.scss',
})
export class EducationEditorComponent {
  readonly ratings = recitationRatings;
  readonly today = studyDay;
  readonly context = inject(MosqueContextService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(EducationApiService);
  private readonly students = inject(StudentsApiService);
  private readonly circles = inject(CirclesApiService);
  private readonly enrollments = inject(EnrollmentsApiService);
  readonly params = toSignal(this.route.paramMap, { initialValue: this.route.snapshot.paramMap });
  readonly studentId = computed(() => this.params().get('id')!);
  readonly id = computed(() => this.params().get('recordId'));
  readonly kind = computed(() => kindValue(this.params().get('kind')));
  private readonly baseScope = mosqueScope(
    () => `${this.studentId()}:${this.kind()}:${this.id() ?? 'new'}`,
  );
  readonly owner = computed(() => (this.kind() ? this.baseScope() : null));
  readonly label = computed(() => (this.kind() ? educationLabels[this.kind()!] : 'نوع غير معروف'));
  readonly confirming = linkedSignal(() => {
    this.owner();
    return false;
  });
  readonly validation = linkedSignal(() => {
    this.owner();
    return '';
  });
  readonly form = new FormGroup({
    juzNumber: new FormControl<number | null>(1, {
      validators: [
        Validators.required,
        Validators.min(1),
        Validators.max(30),
        Validators.pattern(/^\d+$/),
      ],
    }),
    fromPage: new FormControl<number | null>(1, {
      validators: [
        Validators.required,
        Validators.min(1),
        Validators.max(604),
        Validators.pattern(/^\d+$/),
      ],
    }),
    toPage: new FormControl<number | null>(1, {
      validators: [
        Validators.required,
        Validators.min(1),
        Validators.max(604),
        Validators.pattern(/^\d+$/),
      ],
    }),
    occurredAt: new FormControl('', { nonNullable: true }),
    rating: new FormControl<number | null>(null),
    contentText: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(10000)],
    }),
    notes: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(10000)] }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(10000)],
    }),
    dueDate: new FormControl('', { nonNullable: true }),
  });
  readonly read = new ScopedRead(
    this.owner,
    () => {
      const m = this.context.selected()!.id,
        s = this.studentId();
      return forkJoin({
        record: this.id() ? this.api.get(m, s, this.kind()!, this.id()!) : of(null),
        student: visibleOrNull(this.students.get(m, s)),
        current: visibleOrNull(this.enrollments.current(m, s)),
      }).pipe(
        switchMap((base) => {
          const enrollment = base.current?.enrollment;
          if (!enrollment) return of({ ...base, circle: null, assignment: null });
          return forkJoin({
            circle: visibleOrNull(this.circles.get(m, enrollment.circleId)),
            assignment: visibleOrNull(this.circles.teacher(m, enrollment.circleId)),
          }).pipe(switchMap((live) => of({ ...base, ...live })));
        }),
      );
    },
    (value) => {
      this.form.reset(recordForm(value.record));
      this.validation.set('');
      this.confirming.set(false);
      this.write.reset(true);
    },
    () => {
      this.form.reset(recordForm(null));
      this.write.reset();
      this.confirming.set(false);
    },
    () => this.form.reset(recordForm(null)),
  );
  readonly canWrite = computed(() => {
    const d = this.read.value(),
      e = d?.current?.enrollment,
      t = d?.assignment?.teacher,
      r = d?.record;
    return (
      !!this.owner() &&
      !this.read.loading() &&
      !!d?.student?.isActive &&
      d.student.status === 1 &&
      !!this.context.selected()?.isActive &&
      !!d.circle?.isActive &&
      !!e?.isCircleActive &&
      !!e.isMosqueActive &&
      !!t?.isAccountActive &&
      !t.endedAt &&
      (!r || (!r.isClosed && r.enrollmentId === e.id && r.assignmentId === t.id))
    );
  });
  readonly write = new WriteOperation(this.owner, this.canWrite, () => {
    this.read.value.set(null);
    this.form.reset(recordForm(null));
  });
  reload() {
    if (
      (this.id() || !this.read.value()) &&
      !this.write.status().busy &&
      !(this.write.status().failure?.status === 429 && this.write.status().blocked)
    )
      this.read.reload();
  }
  save() {
    this.form.markAllAsTouched();
    const d = this.read.value(),
      kind = this.kind();
    if (!d || !kind || this.form.invalid || !this.canWrite()) return;
    const v = this.form.getRawValue();
    if (!validRange(v.juzNumber!, v.fromPage!, v.toPage!)) {
      this.validation.set('اختر نطاق صفحات صحيحاً ضمن الجزء المحدد، وفق مصحف المدينة برواية حفص.');
      return;
    }
    if (kind !== 'homeworks') {
      if (kind === 'recitations' && !this.ratings[v.rating ?? 0]) {
        this.validation.set('اختر تقييم التسميع قبل الحفظ.');
        return;
      }
      if (!validStudyDay(v.occurredAt)) {
        this.validation.set('اختر تاريخاً صحيحاً لا يتجاوز اليوم.');
        return;
      }
    } else if (
      v.dueDate &&
      (!/^\d{4}-\d{2}-\d{2}$/.test(v.dueDate) ||
        v.dueDate.startsWith('0000') ||
        !Number.isFinite(Date.parse(v.dueDate + 'T00:00:00Z')) ||
        new Date(v.dueDate + 'T00:00:00Z').toISOString().slice(0, 10) !== v.dueDate)
    ) {
      this.validation.set('اختر تاريخ استحقاق صحيحاً أو اتركه فارغاً.');
      return;
    }
    this.validation.set('');
    const body = educationBody(kind, v, d.record),
      m = this.context.selected()!.id,
      s = this.studentId();
    if (!d.record) {
      this.write.run(
        () => this.api.create(m, s, kind, body),
        (created) => {
          this.read.value.set(null);
          void this.router.navigate(['/students', s, 'education', kind, created.id]);
        },
      );
    } else {
      const base = d.record;
      this.write.run(
        () => this.api.patch(m, s, kind, base.id, { ...body, version: base.version }),
        (saved) => {
          this.read.value.set({ ...d, record: saved });
          this.form.reset(recordForm(saved));
        },
      );
    }
  }
  askDelete() {
    if (
      this.canWrite() &&
      this.read.value()?.record &&
      !this.write.status().busy &&
      !this.write.status().blocked
    )
      this.confirming.set(true);
  }
  remove() {
    const base = this.read.value()?.record,
      kind = this.kind();
    if (!this.confirming() || !base || !kind || !this.canWrite()) return;
    this.write.run(
      () => {
        this.confirming.set(false);
        return this.api.remove(
          this.context.selected()!.id,
          this.studentId(),
          kind,
          base.id,
          base.version,
        );
      },
      () => {
        this.read.value.set(null);
        void this.router.navigate(['/students', this.studentId(), 'education', kind]);
      },
    );
  }
  legacy(record: EducationRecord | null) {
    return record && 'recitationAt' in record ? record : null;
  }
  time(record: EducationRecord) {
    return 'recitationAt' in record
      ? record.recitationAt
      : 'revisionAt' in record
        ? record.revisionAt
        : record.createdAt;
  }
}
