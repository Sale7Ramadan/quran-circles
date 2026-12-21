import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { MosqueDetails, MosqueListQuery, MosqueListResponse } from './mosques.models';

@Injectable({ providedIn: 'root' })
export class MosquesApiService {
  private readonly http = inject(HttpClient);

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
