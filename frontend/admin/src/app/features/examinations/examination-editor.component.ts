import { StudentNavigationComponent } from '../../shared/student-navigation.component';
import { InputTextModule } from 'primeng/inputtext';
import { Component, computed, inject, linkedSignal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  FormArray,
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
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
import { ExaminationsApiService } from './examinations.api';
import { examinationResults } from './examinations.models';
import {
  emptyQuestion,
  examinationBody,
  instant,
  recordForm,
  scoresValid,
} from './examination-form';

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
  selector: 'app-examination-editor',
  imports: [
    StudentNavigationComponent,
    InputTextModule,
    DatePipe,
    FormsModule,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    ConfirmActionComponent,
    RequestFeedbackComponent,
  ],
  templateUrl: './examination-editor.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class ExaminationEditorComponent {
  readonly results = examinationResults;
  readonly context = inject(MosqueContextService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(ExaminationsApiService);
  private readonly students = inject(StudentsApiService);
  private readonly circles = inject(CirclesApiService);
  private readonly enrollments = inject(EnrollmentsApiService);
  readonly params = toSignal(this.route.paramMap, { initialValue: this.route.snapshot.paramMap });
  readonly studentId = computed(() => this.params().get('id')!);
  readonly id = computed(() => {
    const value = this.params().get('examId');
    return value === 'new' ? null : value;
  });
  readonly owner = mosqueScope(() => `${this.studentId()}:${this.id() ?? 'new'}`);
  readonly confirming = linkedSignal(() => {
    this.owner();
    return false;
  });
  readonly validation = linkedSignal(() => {
    this.owner();
    return '';
  });
  readonly form = new FormGroup({
    title: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(200)],
    }),
    occurredAt: new FormControl('', { nonNullable: true }),
    result: new FormControl<1 | 2 | null>(1, { validators: [Validators.required] }),
    notes: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(10000)] }),
    questions: new FormArray([this.questionGroup(emptyQuestion(1))]),
  });
  readonly read = new ScopedRead(
    this.owner,
    () => {
      const m = this.context.selected()!.id,
        s = this.studentId();
      return forkJoin({
        record: this.id() ? this.api.get(m, s, this.id()!) : of(null),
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
      this.resetForm(recordForm(value.record));
      this.validation.set('');
      this.confirming.set(false);
      this.write.reset(true);
    },
    () => {
      this.resetForm(recordForm(null));
      this.write.reset();
      this.confirming.set(false);
    },
    () => this.resetForm(recordForm(null)),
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
    this.resetForm(recordForm(null));
  });
  get questions() {
    return this.form.controls.questions;
  }
  questionGroup(value = emptyQuestion(this.questions.length + 1)) {
    return new FormGroup({
      questionNumber: new FormControl<number | null>(value.questionNumber, {
        validators: [Validators.required, Validators.min(1), Validators.pattern(/^\d+$/)],
      }),
      questionText: new FormControl(value.questionText, {
        nonNullable: true,
        validators: [Validators.maxLength(10000)],
      }),
      maxScore: new FormControl<number | null>(value.maxScore),
      obtainedScore: new FormControl<number | null>(value.obtainedScore),
      notes: new FormControl(value.notes, {
        nonNullable: true,
        validators: [Validators.maxLength(10000)],
      }),
    });
  }
  resetForm(value: ReturnType<typeof recordForm>) {
    this.form.reset({
      title: value.title,
      occurredAt: value.occurredAt,
      result: value.result,
      notes: value.notes,
    });
    this.questions.clear();
    for (const question of value.questions) this.questions.push(this.questionGroup(question));
  }
  addQuestion() {
    if (this.questions.length >= 100 || !this.canWrite()) return;
    this.questions.push(this.questionGroup(emptyQuestion(this.questions.length + 1)));
  }
  removeQuestion(index: number) {
    if (this.questions.length <= 1 || !this.canWrite()) return;
    this.questions.removeAt(index);
  }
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
    const d = this.read.value();
    if (!d || this.form.invalid || !this.canWrite()) return;
    const v = this.form.getRawValue();
    if (!v.title.trim() || v.questions.length < 1 || v.questions.length > 100) {
      this.validation.set('العنوان مطلوب، ويلزم سؤال واحد على الأقل وحتى 100 سؤال.');
      return;
    }
    const numbers = v.questions.map((q) => q.questionNumber);
    if (
      numbers.some((n) => !n || n < 1) ||
      new Set(numbers).size !== numbers.length ||
      v.questions.some((q) => !scoresValid(q))
    ) {
      this.validation.set(
        'رقم السؤال فريد وأكبر من أو يساوي 1، والعلامتان معاً أو كلتاهما فارغتان.',
      );
      return;
    }
    const time = v.occurredAt ? instant(v.occurredAt) : null;
    if (
      (this.id() && !v.occurredAt) ||
      (v.occurredAt && !time) ||
      (time && new Date(time).getTime() > Date.now())
    ) {
      this.validation.set('وقت الاختبار مطلوب عند التعديل، ويجب ألا يكون مستقبلياً.');
      return;
    }
    this.validation.set('');
    const body = examinationBody(v, d.record),
      m = this.context.selected()!.id,
      s = this.studentId();
    if (!d.record) {
      this.write.run(
        () => this.api.create(m, s, body),
        (created) => {
          this.read.value.set(null);
          void this.router.navigate(['/students', s, 'examinations', created.id]);
        },
      );
    } else {
      const base = d.record;
      if (!body.examinationAt) {
        this.validation.set('وقت الاختبار مطلوب عند التعديل، ويجب ألا يكون مستقبلياً.');
        return;
      }
      this.write.run(
        () =>
          this.api.replace(m, s, base.id, {
            ...body,
            examinationAt: body.examinationAt,
            version: base.version,
          }),
        (saved) => {
          this.read.value.set({ ...d, record: saved });
          this.resetForm(recordForm(saved));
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
    const base = this.read.value()?.record;
    if (!this.confirming() || !base || !this.canWrite()) return;
    this.write.run(
      () => {
        this.confirming.set(false);
        return this.api.remove(
          this.context.selected()!.id,
          this.studentId(),
          base.id,
          base.version,
        );
      },
      () => {
        this.read.value.set(null);
        void this.router.navigate(['/students', this.studentId(), 'examinations']);
      },
    );
  }
}
