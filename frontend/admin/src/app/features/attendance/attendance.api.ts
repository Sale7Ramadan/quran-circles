import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Page } from '../../shared/scoped-read';
import {
  AttendanceBoard,
  AttendanceChange,
  AttendanceSession,
  AttendanceSummary,
} from './attendance.models';

@Injectable({ providedIn: 'root' })
export class AttendanceApiService {
  private readonly http = inject(HttpClient);
  private base(mosque: string, circle: string) {
    return `/api/v1/mosques/${mosque}/circles/${circle}`;
  }
  board(m: string, c: string, date: string, page: number, pageSize: number) {
    return this.http.get<AttendanceBoard>(this.base(m, c) + '/attendance', {
      params: { date, page, pageSize },
    });
  }
  save(m: string, c: string, date: string, students: AttendanceChange[]) {
    return this.http.patch<void>(
      this.base(m, c) + '/attendance',
      { students },
      { params: { date } },
    );
  }
  remove(m: string, c: string, id: string, version: number) {
    return this.http.delete<void>(this.base(m, c) + '/attendance/' + id, { body: { version } });
  }
  summary(m: string, c: string, fromDate: string, toDate: string) {
    return this.http.get<AttendanceSummary>(this.base(m, c) + '/attendance/summary', {
      params: { fromDate, toDate },
    });
  }
  sessions(m: string, c: string, page: number, pageSize: number) {
    return this.http.get<Page<AttendanceSession>>(this.base(m, c) + '/sessions', {
      params: new HttpParams().set('page', page).set('pageSize', pageSize),
    });
  }
}
