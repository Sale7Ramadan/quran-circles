import { InputTextModule } from 'primeng/inputtext';
import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin, map } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { MosqueContextService } from '../../core/mosque-context.service';
import {
  ScopedRead,
  PageChange,
  bindSearch,
  mosqueScope,
  validPage,
} from '../../shared/scoped-read';
import { PageControlsComponent } from '../../shared/page-controls.component';
import { RequestFeedbackComponent } from '../../shared/request-feedback.component';
import { CirclesApiService } from '../circles/circles.api';
import { EnrollmentsApiService } from './enrollments.api';
@Component({
  selector: 'app-circle-roster',
  imports: [
    InputTextModule,
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    PageControlsComponent,
    RequestFeedbackComponent,
  ],
  template: `
    <div class="heading">
      <div class="heading-copy">
        <p class="eyebrow">المتابعة اليومية</p>
        <h1>طلاب الحلقة وملخص التسجيلات</h1>
        <p>طلاب الحلقة وتسجيلاتهم، مع ملخص واضح للحضور والعضويات.</p>
      </div>
      <a [routerLink]="['/circles', id()]">إدارة الحلقة</a>
    </div>
    @if (!owner()) {
      <p>اختر جامعاً أولاً.</p>
      <a routerLink="/mosques">اختيار الجامع</a>
    } @else {
      <app-request-feedback [failure]="read.failure()" /><label
        >البحث باسم الطالب<input
          pInputText
          [formControl]="search"
          maxlength="150"
          [readOnly]="read.blocked()" /></label
      ><p-button
        label="تحديث القائمة والملخص"
        [disabled]="read.loading() || read.blocked()"
        (onClick)="read.reload()"
      />
      @if (read.loading()) {
        <p role="status">جارٍ التحميل…</p>
      }
      @if (read.value(); as data) {
        <section class="panel">
          <h2>{{ data.circle.name }}</h2>
          <p>
            التسجيلات الحالية: {{ data.summary.currentEnrollmentCount }} — الفترات المنتهية:
            {{ data.summary.endedEnrollmentCount }}
          </p>
          <p class="hint">هذه أعداد التسجيلات، ولا تمثل حضوراً أو إتقاناً.</p>
        </section>
        <section class="panel">
          @if (!data.roster.items.length) {
            <p class="empty-state">لا يوجد طلاب مطابقون.</p>
          }
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th scope="col">الطالب</th>
                  <th scope="col">التحصيل</th>
                  <th scope="col">حساب الطالب</th>
                  <th scope="col">منذ</th>
                  <th scope="col">المتابعة</th>
                </tr>
              </thead>
              <tbody>
                @for (row of data.roster.items; track row.enrollmentId) {
                  <tr>
                    <th>
                      <a [routerLink]="['/students', row.studentId]">{{ row.fullName }}</a>
                    </th>
                    <td>{{ row.educationLevelName }}</td>
                    <td>{{ row.isAccountActive ? 'فعال' : 'موقوف' }}</td>
                    <td>{{ row.enrolledAt | date: 'yyyy-MM-dd HH:mm' }}</td>
                    <td>
                      <a [routerLink]="['/students', row.studentId, 'enrollments']"
                        >التسجيل والنقل</a
                      >
                      ·
                      <a [routerLink]="['/students', row.studentId, 'education', 'recitations']"
                        >التعليم</a
                      >
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <app-page-controls
            [page]="data.roster"
            [disabled]="read.blocked()"
            (changed)="page($event)"
          />
        </section>
      }
    }
  `,
  styleUrl: '../../shared/admin-pages.scss',
})
export class CircleRosterComponent {
  readonly context = inject(MosqueContextService);
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(EnrollmentsApiService);
  private readonly circles = inject(CirclesApiService);
  readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('id')!)), {
    initialValue: this.route.snapshot.paramMap.get('id')!,
  });
  readonly owner = mosqueScope(() => this.id());
  readonly query = signal({ page: 1, pageSize: 30, search: '' });
  readonly search = new FormControl('', { nonNullable: true });
  readonly read = new ScopedRead(
    this.owner,
    () => {
      const m = this.context.selected()!.id,
        q = this.query();
      return forkJoin({
        circle: this.circles.get(m, this.id()),
        roster: this.api.roster(m, this.id(), q.page, q.pageSize, q.search),
        summary: this.api.summary(m, this.id()),
      });
    },
    () => {},
    () => this.query.set({ page: 1, pageSize: 30, search: '' }),
  );
  constructor() {
    bindSearch(
      this.search,
      this.owner,
      this.read.blocked,
      () => this.query().search,
      (search) => {
        if (search.length <= 150) {
          this.query.update((q) => ({ ...q, page: 1, search }));
          this.read.reload();
        }
      },
    );
  }
  page(value: PageChange) {
    if (validPage(value) && !this.read.blocked()) {
      this.query.update((q) => ({ ...q, ...value }));
      this.read.reload();
    }
  }
}
