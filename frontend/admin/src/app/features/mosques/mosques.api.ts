import { changeImage } from '../../shared/image-picker/image-change';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { MosqueDetails, MosqueFields, MosqueListQuery, MosqueListResponse } from './mosques.models';

@Injectable({ providedIn: 'root' })
export class MosquesApiService {
  private readonly http = inject(HttpClient);

  logo(id: string) {
    return this.http.get(`/api/v1/mosques/${encodeURIComponent(id)}/logo`, {
      responseType: 'blob',
      timeout: 15_000,
    });
  }
  changeImage(record: MosqueDetails, change: File | 'remove') {
    const id = record.id;
    return changeImage<MosqueDetails>(
      this.http,
      `/api/v1/mosques/${encodeURIComponent(id)}/logo`,
      record.version,
      change,
    );
  }
  create(body: MosqueFields & { isActive: boolean }) {
    return this.http.post<MosqueDetails>('/api/v1/mosques', body, { timeout: 15_000 });
  }
  patch(id: string, body: Partial<MosqueFields> & { version: number }) {
    return this.http.patch<MosqueDetails>(`/api/v1/mosques/${encodeURIComponent(id)}`, body, {
      timeout: 15_000,
    });
  }
  setActive(id: string, version: number, active: boolean) {
    return this.http.post<void>(
      `/api/v1/mosques/${encodeURIComponent(id)}/${active ? 'activate' : 'deactivate'}`,
      { version },
      { timeout: 15_000 },
    );
  }

  list(query: MosqueListQuery) {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sortBy', query.sortBy)
      .set('sortDirection', query.sortDirection);
    const search = query.search.trim();
    if (search) params = params.set('search', search);
    if (query.isActive !== null) params = params.set('isActive', query.isActive);
    return this.http.get<MosqueListResponse>('/api/v1/mosques', { params, timeout: 15_000 });
  }

  get(id: string) {
    return this.http.get<MosqueDetails>(`/api/v1/mosques/${encodeURIComponent(id)}`, {
      timeout: 15_000,
    });
  }
}
