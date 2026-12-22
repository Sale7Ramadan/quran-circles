import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Page } from '../../shared/scoped-read';
import {
  CreateGuardian,
  Guardian,
  GuardianChild,
  GuardianFields,
  GuardianLink,
  GuardianQuery,
} from './guardians.models';
@Injectable({ providedIn: 'root' })
export class GuardiansApiService {
  private readonly http = inject(HttpClient);
  private base(m: string) {
    return `/api/v1/mosques/${encodeURIComponent(m)}/guardians`;
  }
  private linkPath(m: string, s: string) {
    return `/api/v1/mosques/${encodeURIComponent(m)}/students/${encodeURIComponent(s)}/guardian`;
  }
  list(m: string, q: GuardianQuery) {
    let params = new HttpParams()
      .set('page', q.page)
      .set('pageSize', q.pageSize)
      .set('sortBy', q.sortBy)
      .set('sortDirection', q.sortDirection);
    if (q.search) params = params.set('search', q.search);
    if (q.isActive !== null) params = params.set('isActive', q.isActive);
    return this.http.get<Page<Guardian>>(this.base(m), { params, timeout: 15000 });
  }
  get(m: string, id: string) {
    return this.http.get<Guardian>(`${this.base(m)}/${encodeURIComponent(id)}`, { timeout: 15000 });
  }
  create(m: string, body: CreateGuardian) {
    return this.http.post<GuardianLink>(this.base(m), body, { timeout: 30000 });
  }
  patch(m: string, id: string, body: Partial<GuardianFields> & { version: string | null }) {
    return this.http.patch<Guardian>(`${this.base(m)}/${encodeURIComponent(id)}`, body, {
      timeout: 15000,
    });
  }
  children(m: string, id: string, page: number, pageSize: number) {
    return this.http.get<Page<GuardianChild>>(
      `${this.base(m)}/${encodeURIComponent(id)}/children`,
      { params: { page, pageSize }, timeout: 15000 },
    );
  }
  current(m: string, s: string) {
    return this.http.get<GuardianLink>(this.linkPath(m, s), { timeout: 15000 });
  }
  link(m: string, s: string, userName: string, relationshipConfirmed: boolean) {
    return this.http.post<GuardianLink>(
      this.linkPath(m, s),
      { userName, relationshipConfirmed },
      { timeout: 15000 },
    );
  }
  end(m: string, s: string, linkId: string) {
    return this.http.delete<void>(this.linkPath(m, s), { body: { linkId }, timeout: 15000 });
  }
  setActive(userId: string, active: boolean) {
    return this.http.post<void>(
      `/api/v1/users/${encodeURIComponent(userId)}/${active ? 'activate' : 'deactivate'}`,
      {},
      { timeout: 15000 },
    );
  }
  resetPassword(userId: string, newPassword: string) {
    return this.http.post<void>(
      `/api/v1/users/${encodeURIComponent(userId)}/reset-password`,
      { newPassword },
      { timeout: 30000 },
    );
  }
}
