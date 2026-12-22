import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Page } from '../../shared/scoped-read';
import { Enrollment, RosterStudent, TeacherCircle } from './enrollments.models';
@Injectable({ providedIn: 'root' })
export class EnrollmentsApiService {
  private readonly http = inject(HttpClient);
  private student(m: string, s: string) {
    return `/api/v1/mosques/${encodeURIComponent(m)}/students/${encodeURIComponent(s)}`;
  }
  private circle(m: string, c: string) {
    return `/api/v1/mosques/${encodeURIComponent(m)}/circles/${encodeURIComponent(c)}`;
  }
  current(m: string, s: string) {
    return this.http.get<{ enrollment: Enrollment | null }>(
      `${this.student(m, s)}/enrollments/current`,
      { timeout: 15000 },
    );
  }
  history(m: string, s: string, page: number, pageSize: number) {
    return this.http.get<Page<Enrollment>>(`${this.student(m, s)}/enrollments`, {
      params: { page, pageSize },
      timeout: 15000,
    });
  }
  create(m: string, s: string, circleId: string) {
    return this.http.post<Enrollment>(
      `${this.student(m, s)}/enrollments`,
      { circleId },
      { timeout: 15000 },
    );
  }
  end(m: string, s: string, enrollmentId: string) {
    return this.http.delete<void>(`${this.student(m, s)}/enrollments/current`, {
      body: { enrollmentId },
      timeout: 15000,
    });
  }
  transfer(
    m: string,
    s: string,
    expectedEnrollmentId: string,
    targetCircleId: string,
    reason: string | null,
  ) {
    return this.http.post<Enrollment>(
      `${this.student(m, s)}/transfer`,
      { expectedEnrollmentId, targetCircleId, reason },
      { timeout: 15000 },
    );
  }
  roster(m: string, c: string, page: number, pageSize: number, search: string) {
    return this.http.get<Page<RosterStudent>>(`${this.circle(m, c)}/students`, {
      params: { page, pageSize, ...(search ? { search } : {}) },
      timeout: 15000,
    });
  }
  summary(m: string, c: string) {
    return this.http.get<{
      circleId: string;
      currentEnrollmentCount: number;
      endedEnrollmentCount: number;
    }>(`${this.circle(m, c)}/summary`, { timeout: 15000 });
  }
  teacherCircles(m: string, t: string, history: boolean, page: number, pageSize: number) {
    return this.http.get<Page<TeacherCircle>>(
      `/api/v1/mosques/${encodeURIComponent(m)}/teachers/${encodeURIComponent(t)}/${history ? 'history' : 'circles'}`,
      { params: { page, pageSize }, timeout: 15000 },
    );
  }
}
