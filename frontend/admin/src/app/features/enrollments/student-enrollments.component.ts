import { StudentNavigationComponent } from '../../shared/student-navigation.component';
import { Component, computed, inject, linkedSignal } from '@angular/core';
import { DamascusDatePipe } from '../../shared/damascus-date.pipe';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin, map } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import { PageChange, ScopedRead, mosqueScope, validPage } from '../../shared/scoped-read';
import { WriteOperation } from '../../shared/write-operation';
import {
  PagedPickerComponent,
  PickerLoader,
  PickerOption,
  currentPick,
} from '../../shared/paged-picker.component';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { ConfirmActionComponent } from '../../shared/confirm-action.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { StudentsApiService } from '../students/students.api';
import { CirclesApiService } from '../circles/circles.api';
import { EnrollmentsApiService } from './enrollments.api';

@Component({
  selector: 'app-student-enrollments',
  imports: [
    StudentNavigationComponent,
    DamascusDatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    PagedPickerComponent,
    PageControlsComponent,
    ConfirmActionComponent,
    RequestFeedbackComponent,
  ],
  templateUrl: './student-enrollments.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class StudentEnrollmentsComponent {
  readonly currentPick = currentPick;
  readonly context = inject(MosqueContextService);
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(EnrollmentsApiService);
  private readonly students = inject(StudentsApiService);
  private readonly circles = inject(CirclesApiService);
  readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('id')!)), {
    initialValue: this.route.snapshot.paramMap.get('id')!,
  });
  readonly owner = mosqueScope(() => this.id());
  readonly target = linkedSignal(() => {
    this.owner();
    return null as PickerOption | null;
  });
  readonly action = linkedSignal(() => {
    this.owner();
    return null as 'create' | 'transfer' | 'end' | null;
  });
  readonly historyPage = linkedSignal(() => {
    this.owner();
    return { page: 1, pageSize: 30 };
  });
  readonly reason = new FormControl('', {
    nonNullable: true,
    validators: [Validators.maxLength(500)],
  });
  readonly read = new ScopedRead(
    this.owner,
    () =>
      forkJoin({
        student: this.students.get(this.context.selected()!.id, this.id()),
        current: this.api.current(this.context.selected()!.id, this.id()),
      }),
    () => {
      this.target.set(null);
      this.action.set(null);
      this.reason.reset();
      this.write.reset(true);
    },
    () => {
      this.reason.reset();
      this.write.reset();
    },
    () => this.reason.reset(),
  );
  readonly history = new ScopedRead(this.owner, () =>
    this.api.history(
      this.context.selected()!.id,
      this.id(),
      this.historyPage().page,
      this.historyPage().pageSize,
    ),
  );
  readonly canEnroll = computed(
    () =>
      !!this.read.value()?.student.isActive &&
      this.read.value()?.student.status === 1 &&
      !!this.context.selected()?.isActive,
  );
  readonly write = new WriteOperation(
    this.owner,
    () => !!this.read.value() && !this.read.loading(),
    () => {
      this.read.value.set(null);
      this.history.value.set(null);
      this.reason.reset();
    },
  );
  readonly circleSource: PickerLoader = (search, page, pageSize) =>
    this.circles
      .list(this.context.selected()!.id, {
        page,
        pageSize,
        search,
        isActive: true,
        gender: this.read.value()?.student.gender ?? null,
        levelId: null,
        teacherId: null,
        sortBy: 'name',
        sortDirection: 'asc',
      })
      .pipe(
        map((p) => ({
          ...p,
          items: p.items
            .filter((c) => c.id !== this.read.value()?.current.enrollment?.circleId)
            .map((c) => ({ id: c.id, label: c.name })),
        })),
      );
  reload() {
    if (
      !this.write.status().busy &&
      !(this.write.status().failure?.status === 429 && this.write.status().blocked)
    ) {
      this.read.reload();
      this.history.reload();
    }
  }
  request(action: 'create' | 'transfer' | 'end') {
    const current = this.read.value()?.current.enrollment;
    if (!this.read.value() || this.write.status().busy || this.write.status().blocked) return;
    if (action === 'end' && !current) return;
    if (action === 'create' && (current || !this.canEnroll() || !this.target())) return;
    if (
      action === 'transfer' &&
      (!current || !this.canEnroll() || !this.target() || this.reason.invalid)
    )
      return;
    this.action.set(action);
  }
  confirm() {
    const action = this.action(),
      data = this.read.value(),
      m = this.context.selected()?.id;
    if (!action || !data || !m) return;
    if (action === 'end') {
      const current = data.current.enrollment;
      if (!current) return;
      this.write.run(
        () => {
          this.action.set(null);
          return this.api.end(m, this.id(), current.id);
        },
        () => this.reload(),
      );
      return;
    }
    if (!this.canEnroll() || !this.target() || this.reason.invalid) return;
    const target = this.target()!.id;
    if (action === 'create') {
      if (data.current.enrollment) return;
      this.write.run(
        () => {
          this.action.set(null);
          return this.api.create(m, this.id(), target);
        },
        () => this.reload(),
      );
    } else {
      const current = data.current.enrollment;
      if (!current) return;
      this.write.run(
        () => {
          this.action.set(null);
          return this.api.transfer(
            m,
            this.id(),
            current.id,
            target,
            this.reason.value.trim() || null,
          );
        },
        () => this.reload(),
      );
    }
  }
  message() {
    const a = this.action(),
      name = this.read.value()?.student.fullName ?? '';
    return a === 'end'
      ? `إنهاء التسجيل الحالي للطالب «${name}»؟ تحفظ الفترة والسجلات.`
      : a === 'transfer'
        ? `نقل «${name}» إلى «${this.target()?.label}»؟ تنتهي الفترة الحالية وتبدأ فترة جديدة دون تغيير التاريخ.`
        : `تسجيل «${name}» في «${this.target()?.label}»؟`;
  }
  page(value: PageChange) {
    if (validPage(value) && !this.history.blocked()) {
      this.historyPage.set(value);
      this.history.reload();
    }
  }
}
