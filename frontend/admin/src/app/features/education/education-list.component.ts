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
import { EducationApiService } from './education.api';
import {
  EducationQuery,
  EducationRecord,
  educationLabels,
  recitationRatings,
} from './education.models';
import { instant, kindValue } from './education-form';

@Component({
  selector: 'app-education-list',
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
  templateUrl: './education-list.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class EducationListComponent {
  readonly currentPick = currentPick;
  readonly context = inject(MosqueContextService);
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(EducationApiService);
  private readonly students = inject(StudentsApiService);
  private readonly enrollments = inject(EnrollmentsApiService);
  readonly params = toSignal(this.route.paramMap, { initialValue: this.route.snapshot.paramMap });
  readonly id = computed(() => this.params().get('id')!);
  readonly kind = computed(() => kindValue(this.params().get('kind')));
  private readonly baseScope = mosqueScope(() => `${this.id()}:${this.kind()}`);
  readonly owner = computed(() => (this.kind() ? this.baseScope() : null));
  readonly labels = educationLabels;
  readonly label = computed(() =>
    this.kind() ? educationLabels[this.kind()!] : 'نوع سجل غير معروف',
  );
  private defaults(): EducationQuery {
    return { page: 1, pageSize: 30, enrollmentId: null, fromDate: '', toDate: '' };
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
        records: this.api.list(this.context.selected()!.id, this.id(), this.kind()!, this.query()),
      }),
    () => {},
    () => {
      this.query.set(this.defaults());
      this.filters.reset();
    },
  );
  readonly summary = new ScopedRead(this.owner, () =>
    this.api.summary(this.context.selected()!.id, this.id(), this.query()),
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
    if (this.read.blocked() || this.summary.blocked()) return;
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
    }));
    this.read.reload();
    this.summary.reload();
  }
  page(value: PageChange) {
    if (validPage(value) && !this.read.blocked()) {
      this.query.update((q) => ({ ...q, ...value }));
      this.read.reload();
    }
  }
  rating(row: EducationRecord) {
    return 'recitationAt' in row ? (recitationRatings[row.rating ?? 0] ?? 'غير مقيّم') : '';
  }
  time(row: EducationRecord) {
    return 'recitationAt' in row
      ? row.recitationAt
      : 'revisionAt' in row
        ? row.revisionAt
        : row.createdAt;
  }
}
