import { changeImage } from '../../shared/image-picker/image-change';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { CreateTeacher, PatchTeacher, Teacher, TeacherPage, TeacherQuery } from './teachers.models';

@Injectable({ providedIn: 'root' })
export class TeachersApiService {
  private readonly http = inject(HttpClient);
  private path(mosqueId: string) {
    return `/api/v1/mosques/${encodeURIComponent(mosqueId)}/teachers`;
  }
  list(mosqueId: string, query: TeacherQuery) {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sortBy', query.sortBy)
      .set('sortDirection', query.sortDirection);
    if (query.search.trim()) params = params.set('search', query.search.trim());
    if (query.isActive !== null) params = params.set('isActive', query.isActive);
    if (query.gender !== null) params = params.set('gender', query.gender);
    return this.http.get<TeacherPage>(this.path(mosqueId), { params, timeout: 15_000 });
  }
  get(mosqueId: string, teacherId: string) {
    return this.http.get<Teacher>(`${this.path(mosqueId)}/${encodeURIComponent(teacherId)}`, {
      timeout: 15_000,
    });
  }
  photo(mosqueId: string, id: string) {
    return this.http.get(`${this.path(mosqueId)}/${encodeURIComponent(id)}/photo`, {
      responseType: 'blob',
      timeout: 15_000,
    });
  }
  changeImage(mosqueId: string, record: Teacher, change: File | 'remove') {
    const id = record.id;
    return changeImage<Teacher>(
      this.http,
      `${this.path(mosqueId)}/${encodeURIComponent(id)}/photo`,
      record.version ?? '',
      change,
    );
  }
  create(mosqueId: string, body: CreateTeacher) {
    return this.http.post<Teacher>(this.path(mosqueId), body, { timeout: 30_000 });
  }
  patch(mosqueId: string, teacherId: string, body: PatchTeacher) {
    return this.http.patch<Teacher>(
      `${this.path(mosqueId)}/${encodeURIComponent(teacherId)}`,
      body,
      { timeout: 15_000 },
    );
  }
  link(mosqueId: string, userName: string, relationshipConfirmed: boolean) {
    return this.http.post<Teacher>(
      `${this.path(mosqueId)}/link`,
      { userName, relationshipConfirmed },
      { timeout: 15_000 },
    );
  }
  end(mosqueId: string, teacherId: string, membershipId: string) {
    return this.http.delete<void>(`${this.path(mosqueId)}/${encodeURIComponent(teacherId)}`, {
      body: { membershipId },
      timeout: 15_000,
    });
  }
  setActive(userId: string, active: boolean) {
    return this.http.post<void>(
      `/api/v1/users/${encodeURIComponent(userId)}/${active ? 'activate' : 'deactivate'}`,
      {},
      { timeout: 15_000 },
    );
  }
  resetPassword(userId: string, newPassword: string) {
    return this.http.post<void>(
      `/api/v1/users/${encodeURIComponent(userId)}/reset-password`,
      { newPassword },
      { timeout: 30_000 },
    );
  }
}
