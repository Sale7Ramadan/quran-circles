import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import { ScopedRead, PageChange, mosqueScope, validPage } from '../../shared/scoped-read';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { EnrollmentsApiService } from './enrollments.api';
@Component({
  selector: 'app-teacher-circles',
  imports: [DatePipe, RouterLink, ButtonModule, PageControlsComponent, RequestFeedbackComponent],
  template: `
    <div class="heading">
      <div class="heading-copy">
        <p class="eyebrow">فريق الجامع</p>
        <h1>حلقات المعلم وتاريخ تعييناته</h1>
        <p>التعيينات الحالية والسابقة للمعلم داخل الجامع.</p>
      </div>
      <a [routerLink]="['/teachers', id()]">بيانات المعلم</a>
    </div>
    @if (!owner()) {
      <p>اختر جامعاً أولاً.</p>
      <a routerLink="/mosques">اختيار الجامع</a>
    } @else {
      <label
        >الفترات<select
          [value]="query().history ? 'history' : 'current'"
          [disabled]="read.blocked()"
          (change)="filter($event)"
        >
          <option value="current">الحالية</option>
          <option value="history">كل التاريخ</option>
        </select></label
      ><app-request-feedback [failure]="read.failure()" /><p-button
        label="تحديث"
        [disabled]="read.loading() || read.blocked()"
        (onClick)="read.reload()"
      />
      @if (read.value(); as p) {
        @if (!p.items.length) {
          <p class="empty-state">لا توجد تعيينات مطابقة ضمن الجامع.</p>
        }
        <section class="panel">
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th scope="col">الحلقة</th>
                  <th scope="col">حالتها</th>
                  <th scope="col">بداية التعيين</th>
                  <th scope="col">نهايته</th>
                </tr>
              </thead>
              <tbody>
                @for (row of p.items; track row.assignmentId) {
                  <tr>
                    <th>
                      <a [routerLink]="['/circles', row.circleId]">{{ row.circleName }}</a>
                    </th>
                    <td>{{ row.isCircleActive ? 'فعالة' : 'موقوفة' }}</td>
                    <td>{{ row.assignedAt | date: 'yyyy-MM-dd HH:mm' }}</td>
                    <td>{{ row.endedAt ? (row.endedAt | date: 'yyyy-MM-dd HH:mm') : 'حالي' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <app-page-controls [page]="p" [disabled]="read.blocked()" (changed)="page($event)" />
        </section>
      }
    }
  `,
  styleUrl: '../../shared/admin-pages.scss',
})
export class TeacherCirclesComponent {
  readonly context = inject(MosqueContextService);
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(EnrollmentsApiService);
  readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('id')!)), {
    initialValue: this.route.snapshot.paramMap.get('id')!,
  });
  readonly owner = mosqueScope(() => this.id());
  readonly query = signal({ page: 1, pageSize: 30, history: false });
  readonly read = new ScopedRead(
    this.owner,
    () => {
      const q = this.query();
      return this.api.teacherCircles(
        this.context.selected()!.id,
        this.id(),
        q.history,
        q.page,
        q.pageSize,
      );
    },
    () => {},
    () => this.query.set({ page: 1, pageSize: 30, history: false }),
  );
  filter(event: Event) {
    if (this.read.blocked()) return;
    this.query.update((q) => ({
      ...q,
      page: 1,
      history: (event.target as HTMLSelectElement).value === 'history',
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
