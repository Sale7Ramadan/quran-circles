import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Page } from '../../shared/scoped-read';
import {
  EducationKind,
  EducationQuery,
  EducationRecord,
  EducationWrite,
  StudentEducationSummary,
} from './education.models';
@Injectable({ providedIn: 'root' })
export class EducationApiService {
  private readonly http = inject(HttpClient);
  private base(m: string, s: string) {
    return `/api/v1/mosques/${encodeURIComponent(m)}/students/${encodeURIComponent(s)}`;
  }
  private params(q: EducationQuery, paged = true) {
    let params = new HttpParams();
    if (paged) params = params.set('page', q.page).set('pageSize', q.pageSize);
    if (q.enrollmentId) params = params.set('enrollmentId', q.enrollmentId);
    if (q.fromDate) params = params.set('fromDate', q.fromDate);
    if (q.toDate) params = params.set('toDate', q.toDate);
    return params;
  }
  list(m: string, s: string, kind: EducationKind, q: EducationQuery) {
    return this.http.get<Page<EducationRecord>>(`${this.base(m, s)}/${kind}`, {
      params: this.params(q),
      timeout: 15000,
    });
  }
  get(m: string, s: string, kind: EducationKind, id: string) {
    return this.http.get<EducationRecord>(`${this.base(m, s)}/${kind}/${encodeURIComponent(id)}`, {
      timeout: 15000,
    });
  }
  create(m: string, s: string, kind: EducationKind, body: EducationWrite) {
    return this.http.post<EducationRecord>(`${this.base(m, s)}/${kind}`, body, { timeout: 15000 });
  }
  patch(
    m: string,
    s: string,
    kind: EducationKind,
    id: string,
    body: EducationWrite & { version: number },
  ) {
    return this.http.patch<EducationRecord>(
      `${this.base(m, s)}/${kind}/${encodeURIComponent(id)}`,
      body,
      { timeout: 15000 },
    );
  }
  remove(m: string, s: string, kind: EducationKind, id: string, version: number) {
    return this.http.delete<void>(`${this.base(m, s)}/${kind}/${encodeURIComponent(id)}`, {
      body: { version },
      timeout: 15000,
    });
  }
  summary(m: string, s: string, q: EducationQuery) {
    return this.http.get<StudentEducationSummary>(`${this.base(m, s)}/summary`, {
      params: this.params(q, false),
      timeout: 15000,
    });
  }
}
