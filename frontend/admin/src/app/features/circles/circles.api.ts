import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Page } from '../../shared/scoped-read';
import {
  Circle,
  CircleFields,
  CircleQuery,
  CircleSchedule,
  CircleSchedulesResponse,
  CircleTeacher,
  CircleTeacherResponse,
} from './circles.models';
@Injectable({ providedIn: 'root' })
export class CirclesApiService {
  private readonly http = inject(HttpClient);
  private base(m: string) {
    return `/api/v1/mosques/${encodeURIComponent(m)}/circles`;
  }
  private item(m: string, id: string) {
    return `${this.base(m)}/${encodeURIComponent(id)}`;
  }
  list(m: string, q: CircleQuery) {
    let params = new HttpParams()
      .set('page', q.page)
      .set('pageSize', q.pageSize)
      .set('sortBy', q.sortBy)
      .set('sortDirection', q.sortDirection);
    if (q.search) params = params.set('search', q.search);
    if (q.isActive !== null) params = params.set('isActive', q.isActive);
    if (q.gender !== null) params = params.set('gender', q.gender);
    if (q.levelId) params = params.set('levelId', q.levelId);
    if (q.teacherId) params = params.set('teacherId', q.teacherId);
    return this.http.get<Page<Circle>>(this.base(m), { params, timeout: 15000 });
  }
  get(m: string, id: string) {
    return this.http.get<Circle>(this.item(m, id), { timeout: 15000 });
  }
  create(m: string, body: CircleFields) {
    return this.http.post<Circle>(this.base(m), { ...body, schedules: [] }, { timeout: 15000 });
  }
  patch(m: string, id: string, body: Partial<CircleFields> & { version: number }) {
    return this.http.patch<Circle>(this.item(m, id), body, { timeout: 15000 });
  }
  setActive(m: string, id: string, version: number, active: boolean) {
    return this.http.post<void>(
      `${this.item(m, id)}/${active ? 'activate' : 'deactivate'}`,
      { version },
      { timeout: 15000 },
    );
  }
  remove(m: string, id: string, version: number) {
    return this.http.delete<void>(this.item(m, id), { body: { version }, timeout: 15000 });
  }
  teacher(m: string, id: string) {
    return this.http.get<CircleTeacherResponse>(`${this.item(m, id)}/teacher`, { timeout: 15000 });
  }
  assign(m: string, id: string, version: number, teacherId: string) {
    return this.http.put<CircleTeacherResponse>(
      `${this.item(m, id)}/teacher`,
      { version, teacherId },
      { timeout: 15000 },
    );
  }
  endTeacher(m: string, id: string, version: number) {
    return this.http.delete<void>(`${this.item(m, id)}/teacher`, {
      body: { version },
      timeout: 15000,
    });
  }
  teacherHistory(m: string, id: string, page: number, pageSize: number) {
    return this.http.get<Page<CircleTeacher>>(`${this.item(m, id)}/teacher-history`, {
      params: { page, pageSize },
      timeout: 15000,
    });
  }
  schedules(m: string, id: string) {
    return this.http.get<CircleSchedulesResponse>(`${this.item(m, id)}/schedules`, {
      timeout: 15000,
    });
  }
  replaceSchedules(m: string, id: string, version: number, schedules: CircleSchedule[]) {
    return this.http.put<CircleSchedulesResponse>(
      `${this.item(m, id)}/schedules`,
      { version, schedules },
      { timeout: 15000 },
    );
  }
}
