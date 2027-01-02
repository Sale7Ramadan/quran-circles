import { Component, computed, inject, linkedSignal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MosqueContextService } from '../../core/mosque-context.service';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { PageChange, ScopedRead, mosqueScope, validPage } from '../../shared/scoped-read';
import { damascusToday } from '../attendance/attendance-form';
import { ReportsApiService } from '../reports/reports.api';
import {
  TeacherAttendanceFilters,
  TeacherAttendancePeriod,
  TeacherAttendanceReportApi,
} from './teacher-attendance-report.api';

@Component({
  selector: 'app-teacher-attendance-report',
  imports: [FormsModule, RouterLink, PageControlsComponent, RequestFeedbackComponent],
  templateUrl: './teacher-attendance-report.component.html',
  styleUrl: './teacher-attendance-report.component.scss',
})
export class TeacherAttendanceReportComponent {
  readonly context = inject(MosqueContextService);
  private readonly api = inject(TeacherAttendanceReportApi);
  private readonly reports = inject(ReportsApiService);
  readonly owner = mosqueScope();
  readonly today = damascusToday;
  readonly periods: ReadonlyArray<{ id: TeacherAttendancePeriod; label: string }> = [
    { id: 'day', label: 'يومي' },
    { id: 'week', label: 'أسبوعي' },
    { id: 'month', label: 'شهري' },
  ];

  readonly state = linkedSignal((): TeacherAttendanceFilters => {
    this.owner();
    return { period: 'day', date: this.today(), teacherId: '', page: 1, pageSize: 30 };
  });
  readonly dateInput = linkedSignal(() => this.state().date);
  readonly options = new ScopedRead(this.owner, () =>
    this.reports.options(this.context.selected()!.id),
  );

  private readonly readKey = computed(() =>
    this.owner() ? this.owner() + JSON.stringify(this.state()) : null,
  );
  readonly read = new ScopedRead(this.readKey, () =>
    this.api.read(this.context.selected()!.id, this.state()),
  );
  readonly page = computed(() => {
    const report = this.read.value();
    if (!report) return null;
    const { page, pageSize } = this.state();
    return {
      page,
      pageSize,
      totalCount: report.totalCount,
      totalPages: Math.ceil(report.totalCount / pageSize),
      hasNextPage: page * pageSize < report.totalCount,
      hasPreviousPage: page > 1,
    };
  });

  period(period: TeacherAttendancePeriod) {
    this.state.update((s) => ({ ...s, period, page: 1 }));
  }

  applyDate() {
    const date = this.dateInput();
    if (!date || date < '1900-01-01' || date > this.today()) return;
    this.state.update((s) => ({ ...s, date, page: 1 }));
  }

  teacher(teacherId: string) {
    this.state.update((s) => ({ ...s, teacherId, page: 1 }));
  }

  turn(page: PageChange) {
    if (validPage(page)) this.state.update((s) => ({ ...s, ...page }));
  }
}
