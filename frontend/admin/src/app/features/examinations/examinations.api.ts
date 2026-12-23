import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Page } from '../../shared/scoped-read';
import {
  Examination,
  ExaminationBase,
  ExaminationQuery,
  ExaminationWrite,
} from './examinations.models';

@Injectable({ providedIn: 'root' })
export class ExaminationsApiService {
  private readonly http = inject(HttpClient);
  private base(m: string, s: string) {
    return `/api/v1/mosques/${encodeURIComponent(m)}/students/${encodeURIComponent(s)}/examinations`;
  }
  private params(q: ExaminationQuery) {
    let params = new HttpParams().set('page', q.page).set('pageSize', q.pageSize);
    if (q.enrollmentId) params = params.set('enrollmentId', q.enrollmentId);
    if (q.fromDate) params = params.set('fromDate', q.fromDate);
    if (q.toDate) params = params.set('toDate', q.toDate);
    if (q.result) params = params.set('result', q.result);
    return params;
  }
  list(m: string, s: string, q: ExaminationQuery) {
    return this.http.get<Page<ExaminationBase>>(this.base(m, s), {
      params: this.params(q),
      timeout: 15000,
    });
  }
  get(m: string, s: string, id: string) {
    return this.http.get<Examination>(`${this.base(m, s)}/${encodeURIComponent(id)}`, {
      timeout: 15000,
    });
  }
  create(m: string, s: string, body: ExaminationWrite) {
    return this.http.post<Examination>(this.base(m, s), body, { timeout: 15000 });
  }
  replace(m: string, s: string, id: string, body: ExaminationWrite & { version: number }) {
    return this.http.put<Examination>(`${this.base(m, s)}/${encodeURIComponent(id)}`, body, {
      timeout: 15000,
    });
  }
  remove(m: string, s: string, id: string, version: number) {
    return this.http.delete<void>(`${this.base(m, s)}/${encodeURIComponent(id)}`, {
      body: { version },
      timeout: 15000,
    });
  }
}
