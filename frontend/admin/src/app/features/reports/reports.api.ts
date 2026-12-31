import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { ReportOptions, ReportPage, ReportState, reportParams } from './reports.models';

@Injectable({ providedIn: 'root' })
export class ReportsApiService {
  private readonly http = inject(HttpClient);
  private base(id: string) {
    return '/api/v1/mosques/' + encodeURIComponent(id) + '/reports';
  }
  options(id: string) {
    return this.http.get<ReportOptions>(this.base(id) + '/options');
  }
  read(id: string, state: ReportState) {
    return this.http.get<ReportPage>(this.base(id) + '/' + state.kind, {
      params: reportParams(state),
    });
  }
  download(id: string, state: ReportState, format: 'pdf' | 'xlsx') {
    return this.http.get(this.base(id) + '/' + state.kind + '/export', {
      params: reportParams(state, format),
      responseType: 'blob',
    });
  }
}
