import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { CircleLevel, CircleLevelFields } from './circle-levels.models';
@Injectable({ providedIn: 'root' })
export class CircleLevelsApiService {
  private readonly http = inject(HttpClient);
  private path(mosqueId: string) {
    return `/api/v1/mosques/${encodeURIComponent(mosqueId)}/circle-levels`;
  }
  list(mosqueId: string, isActive: boolean | null) {
    const params =
      isActive === null ? new HttpParams() : new HttpParams().set('isActive', isActive);
    return this.http.get<CircleLevel[]>(this.path(mosqueId), { params, timeout: 15_000 });
  }
  create(mosqueId: string, body: CircleLevelFields) {
    return this.http.post<CircleLevel>(this.path(mosqueId), body, { timeout: 15_000 });
  }
  patch(mosqueId: string, id: string, body: Partial<CircleLevelFields> & { version: number }) {
    return this.http.patch<CircleLevel>(`${this.path(mosqueId)}/${encodeURIComponent(id)}`, body, {
      timeout: 15_000,
    });
  }
  setActive(mosqueId: string, id: string, version: number, active: boolean) {
    return this.http.post<void>(
      `${this.path(mosqueId)}/${encodeURIComponent(id)}/${active ? 'activate' : 'deactivate'}`,
      { version },
      { timeout: 15_000 },
    );
  }
  remove(mosqueId: string, id: string, version: number) {
    return this.http.delete<void>(`${this.path(mosqueId)}/${encodeURIComponent(id)}`, {
      body: { version },
      timeout: 15_000,
    });
  }
}
