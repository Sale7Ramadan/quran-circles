import { DamascusDatePipe, formatScheduleTime } from '../../shared/damascus-date.pipe';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { MosqueContextService } from '../../core/mosque-context.service';
import { PageChange, ScopedRead, mosqueScope, validPage } from '../../shared/scoped-read';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { ConfirmActionComponent } from '../../shared/confirm-action.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { WriteOperation } from '../../shared/write-operation';
import { AttendanceApiService } from './attendance.api';
import { AttendanceRow } from './attendance.models';
import { attendanceChanges, damascusToday, nextDate, validAttendanceDate } from './attendance-form';

@Component({
  selector: 'app-circle-attendance',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    PageControlsComponent,
    ConfirmActionComponent,
    RequestFeedbackComponent,
    DamascusDatePipe,
  ],
  templateUrl: './circle-attendance.component.html',
  styleUrl: '../../shared/admin-pages.scss',
})
export class CircleAttendanceComponent {
  readonly today = damascusToday;
  readonly scheduleTime = formatScheduleTime;
  readonly context = inject(MosqueContextService);
  private readonly api = inject(AttendanceApiService);
  private readonly route = inject(ActivatedRoute);
  readonly params = toSignal(this.route.paramMap, { initialValue: this.route.snapshot.paramMap });
  readonly id = computed(() => this.params().get('id')!);
  readonly date = signal(damascusToday());
  readonly dateInput = new FormControl(this.date(), { nonNullable: true });
  readonly owner = mosqueScope(() => `${this.id()}:${this.date()}`);
  private page = { page: 1, pageSize: 30 };
  private historyPage = { page: 1, pageSize: 30 };
  private formOwner: string | null = null;
  readonly rows = new FormArray<
    FormGroup<{ status: FormControl<number | null>; notes: FormControl<string> }>
  >([]);
  readonly validation = linkedSignal(() => {
    this.owner();
    return '';
  });
  readonly deleting = linkedSignal(() => {
    this.owner();
    return null as AttendanceRow | null;
  });
  readonly read = new ScopedRead(
    this.owner,
    () => {
      const m = this.context.selected()!.id,
        c = this.id(),
        date = this.date();
      return forkJoin({
        board: this.api.board(m, c, date, this.page.page, this.page.pageSize),
        summary: this.api.summary(m, c, date, nextDate(date)),
      });
    },
    (data) => {
      this.restoreRows(data.board.students.items);
      this.write.reset(true);
      this.validation.set('');
      this.deleting.set(null);
    },
    () => {
      this.page = { page: 1, pageSize: 30 };
      this.rows.clear();
      this.formOwner = null;
      this.write.reset();
      this.deleting.set(null);
      this.dateInput.setValue(this.date(), { emitEvent: false });
    },
    () => {
      this.rows.clear();
      this.formOwner = null;
      this.deleting.set(null);
    },
  );
  readonly history = new ScopedRead(
    this.owner,
    () =>
      this.api.sessions(
        this.context.selected()!.id,
        this.id(),
        this.historyPage.page,
        this.historyPage.pageSize,
      ),
    () => {},
    () => {
      this.historyPage = { page: 1, pageSize: 30 };
    },
  );
  readonly canWrite = computed(
    () =>
      !!this.owner() &&
      !!this.read.value()?.board.canWrite &&
      this.formOwner === this.owner() &&
      !this.read.loading(),
  );
  readonly write = new WriteOperation(this.owner, this.canWrite, () => {
    this.read.value.set(null);
    this.rows.clear();
    this.formOwner = null;
  });
  private restoreRows(rows: AttendanceRow[]) {
    this.rows.clear();
    for (const row of rows)
      this.rows.push(
        new FormGroup({
          status: new FormControl<number | null>(row.status),
          notes: new FormControl(row.notes ?? '', {
            nonNullable: true,
            validators: [Validators.maxLength(10000)],
          }),
        }),
      );
    this.formOwner = this.owner();
  }
  hasChanges() {
    const rows = this.read.value()?.board.students.items;
    return (
      !!rows &&
      this.formOwner === this.owner() &&
      attendanceChanges(rows, this.rows.getRawValue())?.length !== 0
    );
  }
  cancelEdits() {
    const rows = this.read.value()?.board.students.items;
    if (rows && !this.write.status().busy) {
      this.restoreRows(rows);
      this.validation.set('');
    }
  }
  applyDate(value = this.dateInput.value) {
    if (this.write.status().busy || this.write.status().blocked || this.hasChanges()) return;
    if (!validAttendanceDate(value, damascusToday())) {
      this.validation.set('اختر تاريخاً صحيحاً لا يتجاوز اليوم بتوقيت دمشق.');
      return;
    }
    this.dateInput.setValue(value);
    this.validation.set('');
    this.date.set(value);
  }
  reload() {
    if (
      !this.write.status().busy &&
      !(this.write.status().blocked && this.write.status().failure?.status === 429)
    ) {
      this.deleting.set(null);
      this.read.reload();
      this.history.reload();
    }
  }
  changePage(value: PageChange) {
    if (
      validPage(value) &&
      !this.write.status().busy &&
      !this.write.status().blocked &&
      !this.hasChanges() &&
      !this.read.blocked()
    ) {
      this.page = value;
      this.read.reload();
    }
  }
  changeHistoryPage(value: PageChange) {
    if (validPage(value) && !this.history.blocked()) {
      this.historyPage = value;
      this.history.reload();
    }
  }
  save() {
    const data = this.read.value();
    if (!data || !this.canWrite() || this.rows.invalid) return;
    const changes = attendanceChanges(data.board.students.items, this.rows.getRawValue());
    if (changes === null) {
      this.validation.set('اختر حالة صالحة لكل طالب عدّلت بياناته؛ الملاحظات حتى 10,000 محرف.');
      return;
    }
    if (!changes.length) {
      this.validation.set('لا توجد تغييرات للحفظ.');
      return;
    }
    this.validation.set('');
    this.write.run(
      () => this.api.save(this.context.selected()!.id, this.id(), this.date(), changes),
      () => {
        this.read.reload();
        this.history.reload();
      },
    );
  }
  askDelete(row: AttendanceRow) {
    if (
      this.canWrite() &&
      row.canWrite &&
      !row.isClosed &&
      row.recordId &&
      row.version &&
      !this.write.status().busy &&
      !this.write.status().blocked &&
      !this.hasChanges() &&
      this.read.value()?.board.students.items.some((r) => r === row)
    )
      this.deleting.set(row);
  }
  confirmDelete() {
    const row = this.deleting();
    if (
      !row?.recordId ||
      !row.version ||
      !this.canWrite() ||
      !row.canWrite ||
      row.isClosed ||
      !this.read.value()?.board.students.items.some((r) => r === row)
    )
      return;
    this.write.run(
      () => {
        this.deleting.set(null);
        return this.api.remove(this.context.selected()!.id, this.id(), row.recordId!, row.version!);
      },
      () => this.read.reload(),
    );
  }
}
