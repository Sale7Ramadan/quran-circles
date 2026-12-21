import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  AdminAssignment,
  AdminAssignmentPage,
  AdminQuery,
  CreateAdmin,
  MosqueAdmin,
  MosqueAdminPage,
} from './mosque-admins.models';
@Injectable({ providedIn: 'root' })
export class MosqueAdminsApiService {
  private readonly http = inject(HttpClient);
  list(query: AdminQuery) {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sortBy', query.sortBy)
      .set('sortDirection', query.sortDirection);
    if (query.search.trim()) params = params.set('search', query.search.trim());
    if (query.isActive !== null) params = params.set('isActive', query.isActive);
    return this.http.get<MosqueAdminPage>('/api/v1/mosque-admins', { params, timeout: 15_000 });
  }
  get(id: string) {
    return this.http.get<MosqueAdmin>(`/api/v1/mosque-admins/${encodeURIComponent(id)}`, {
      timeout: 15_000,
    });
  }
  create(body: CreateAdmin) {
    return this.http.post<MosqueAdmin>('/api/v1/mosque-admins', body, { timeout: 30_000 });
  }
  patch(
    id: string,
    body: { version: string | null; userName?: string; phoneNumber?: string | null },
  ) {
    return this.http.patch<MosqueAdmin>(`/api/v1/mosque-admins/${encodeURIComponent(id)}`, body, {
      timeout: 15_000,
    });
  }
  setActive(id: string, active: boolean) {
    return this.http.post<void>(
      `/api/v1/users/${encodeURIComponent(id)}/${active ? 'activate' : 'deactivate'}`,
      {},
      { timeout: 15_000 },
    );
  }
  resetPassword(id: string, newPassword: string) {
    return this.http.post<void>(
      `/api/v1/users/${encodeURIComponent(id)}/reset-password`,
      { newPassword },
      { timeout: 30_000 },
    );
  }
  assignments(mosqueId: string, page = 1) {
    return this.http.get<AdminAssignmentPage>(
      `/api/v1/mosques/${encodeURIComponent(mosqueId)}/admins`,
      { params: { page, pageSize: 30 }, timeout: 15_000 },
    );
  }
  assign(mosqueId: string, userId: string) {
    return this.http.post<AdminAssignment>(
      `/api/v1/mosques/${encodeURIComponent(mosqueId)}/admins`,
      { userId },
      { timeout: 15_000 },
    );
  }
  end(mosqueId: string, assignmentId: string) {
    return this.http.delete<void>(
      `/api/v1/mosques/${encodeURIComponent(mosqueId)}/admins/${encodeURIComponent(assignmentId)}`,
      { timeout: 15_000 },
    );
  }
}
