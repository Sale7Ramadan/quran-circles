import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { CreateStudent, PatchStudent, Student, StudentPage, StudentQuery } from './students.models';

@Injectable({ providedIn: 'root' })
export class StudentsApiService {
  private readonly http = inject(HttpClient);
  private path(mosqueId: string) {
    return `/api/v1/mosques/${encodeURIComponent(mosqueId)}/students`;
  }
  list(mosqueId: string, query: StudentQuery) {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sortBy', query.sortBy)
      .set('sortDirection', query.sortDirection);
    if (query.search.trim()) params = params.set('search', query.search.trim());
    if (query.isActive !== null) params = params.set('isActive', query.isActive);
    if (query.status !== null) params = params.set('status', query.status);
    if (query.gender !== null) params = params.set('gender', query.gender);
    if (query.educationLevelId !== null)
      params = params.set('educationLevelId', query.educationLevelId);
    if (query.country.trim()) params = params.set('country', query.country.trim());
    if (query.unenrolledOnly) params = params.set('unenrolledOnly', true);
    return this.http.get<StudentPage>(this.path(mosqueId), { params, timeout: 15_000 });
  }
  get(mosqueId: string, studentId: string) {
    return this.http.get<Student>(`${this.path(mosqueId)}/${encodeURIComponent(studentId)}`, {
      timeout: 15_000,
    });
  }
  create(mosqueId: string, body: CreateStudent) {
    return this.http.post<Student>(this.path(mosqueId), body, { timeout: 30_000 });
  }
  patch(mosqueId: string, studentId: string, body: PatchStudent) {
    return this.http.patch<Student>(
      `${this.path(mosqueId)}/${encodeURIComponent(studentId)}`,
      body,
      { timeout: 15_000 },
    );
  }
  end(mosqueId: string, studentId: string, membershipId: string) {
    return this.http.delete<void>(`${this.path(mosqueId)}/${encodeURIComponent(studentId)}`, {
      body: { membershipId },
      timeout: 15_000,
    });
  }
  reactivate(mosqueId: string, studentId: string, membershipId: string) {
    return this.http.post<Student>(
      `${this.path(mosqueId)}/${encodeURIComponent(studentId)}/reactivate`,
      { membershipId },
      { timeout: 15_000 },
    );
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
