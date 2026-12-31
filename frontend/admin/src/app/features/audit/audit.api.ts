import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Page } from '../../shared/scoped-read';
import { AuditDetails, AuditFilters, AuditRow, queryParams } from './audit.models';

@Injectable({ providedIn: 'root' })
export class AuditApiService {
  private readonly http = inject(HttpClient);
  list(base: string, filters: AuditFilters, page: number, pageSize: number) {
    return this.http.get<Page<AuditRow>>(base, { params: queryParams(filters, page, pageSize) });
  }
  details(base: string, id: string) {
    return this.http.get<AuditDetails>(base + '/' + encodeURIComponent(id));
  }
}
