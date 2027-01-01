import { StudentNavigationComponent } from '../../shared/student-navigation.component';
import { InputTextModule } from 'primeng/inputtext';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { DamascusDatePipe } from '../../shared/damascus-date.pipe';
import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, forkJoin, map, of, throwError } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import { ScopedRead, PageChange, mosqueScope, validPage } from '../../shared/scoped-read';
import {
  PagedPickerComponent,
  PickerLoader,
  PickerOption,
  currentPick,
} from '../../shared/paged-picker.component';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { StudentsApiService } from '../students/students.api';
import { EnrollmentsApiService } from '../enrollments/enrollments.api';
import { ExaminationsApiService } from './examinations.api';
import { ExaminationQuery, examinationResults } from './examinations.models';
import { instant } from './examination-form';

@Component({
  selector: 'app-examination-list',
  imports: [
    StudentNavigationComponent,
    InputTextModule,
    DamascusDatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    PagedPickerComponent,
    PageControlsComponent,
    RequestFeedbackComponent,
  ],
  templateUrl: './examination-list.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class ExaminationListComponent {
  readonly currentPick = currentPick;
  readonly results = examinationResults;
  readonly context = inject(MosqueContextService);
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(ExaminationsApiService);
  private readonly students = inject(StudentsApiService);
  private readonly enrollments = inject(EnrollmentsApiService);
  readonly params = toSignal(this.route.paramMap, { initialValue: this.route.snapshot.paramMap });
  readonly id = computed(() => this.params().get('id')!);
  readonly owner = mosqueScope(() => this.id());
  private defaults(): ExaminationQuery {
    return { page: 1, pageSize: 30, enrollmentId: null, fromDate: '', toDate: '', result: null };
  }
  readonly query = signal(this.defaults());
  readonly enrollment = linkedSignal(() => {
    this.owner();
    return null as PickerOption | null;
  });
  readonly validation = linkedSignal(() => {
    this.owner();
    return '';
  });
  readonly filters = new FormGroup({
    fromDate: new FormControl('', { nonNullable: true }),
    toDate: new FormControl('', { nonNullable: true }),
    result: new FormControl<'' | '1' | '2'>('', { nonNullable: true }),
  });
  readonly read = new ScopedRead(
    this.owner,
    () =>
      forkJoin({
        student: this.students
          .get(this.context.selected()!.id, this.id())
          .pipe(
            catchError((e: unknown) =>
              e instanceof HttpErrorResponse && [403, 404].includes(e.status)
                ? of(null)
                : throwError(() => e),
            ),
          ),
        records: this.api.list(this.context.selected()!.id, this.id(), this.query()),
      }),
    () => {},
    () => {
      this.query.set(this.defaults());
      this.filters.reset();
    },
  );
  readonly enrollmentSource: PickerLoader = (_search, page, pageSize) =>
    this.enrollments.history(this.context.selected()!.id, this.id(), page, pageSize).pipe(
      map((p) => ({
        ...p,
        items: p.items.map((e) => ({
          id: e.id,
          label: `${e.circleName} — ${e.enrolledAt.slice(0, 10)} — ${e.endedAt ? 'منتهية' : 'حالية'}`,
        })),
      })),
    );
  apply(value: PickerOption | null = this.enrollment()) {
    if (this.read.blocked()) return;
    const raw = this.filters.getRawValue(),
      from = raw.fromDate ? instant(raw.fromDate) : '',
      to = raw.toDate ? instant(raw.toDate) : '';
    if (from === null || to === null || (from && to && from >= to)) {
      this.validation.set('اختر فترة زمنية صحيحة؛ النهاية بعد البداية.');
      return;
    }
    this.validation.set('');
    this.enrollment.set(value);
    this.query.update((q) => ({
      ...q,
      page: 1,
      enrollmentId: value?.id ?? null,
      fromDate: from || '',
      toDate: to || '',
      result: raw.result === '1' || raw.result === '2' ? (Number(raw.result) as 1 | 2) : null,
    }));
    this.read.reload();
  }
  page(value: PageChange) {
    if (validPage(value) && !this.read.blocked()) {
      this.query.update((q) => ({ ...q, ...value }));
      this.read.reload();
    }
  }
}
