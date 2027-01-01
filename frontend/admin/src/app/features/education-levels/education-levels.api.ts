import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { EducationLevel, EducationLevelFields } from './education-levels.models';
@Injectable({ providedIn: 'root' })
export class EducationLevelsApiService {
  private readonly http = inject(HttpClient);
  list(isActive: boolean | null) {
    const params =
      isActive === null ? new HttpParams() : new HttpParams().set('isActive', isActive);
    return this.http.get<EducationLevel[]>('/api/v1/education-levels', { params, timeout: 15_000 });
  }
  permissions() {
    return this.http.get<{ canWrite: boolean }>('/api/v1/education-levels/permissions', {
      timeout: 15_000,
    });
  }
  create(body: EducationLevelFields) {
    return this.http.post<EducationLevel>('/api/v1/education-levels', body, { timeout: 15_000 });
  }
  patch(id: number, body: Partial<EducationLevelFields> & { version: number }) {
    return this.http.patch<EducationLevel>(`/api/v1/education-levels/${id}`, body, {
      timeout: 15_000,
    });
  }
  setActive(id: number, version: number, active: boolean) {
    return this.http.post<void>(
      `/api/v1/education-levels/${id}/${active ? 'activate' : 'deactivate'}`,
      { version },
      { timeout: 15_000 },
    );
  }
  remove(id: number, version: number) {
    return this.http.delete<void>(`/api/v1/education-levels/${id}`, {
      body: { version },
      timeout: 15_000,
    });
  }
}
