import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

export type TeacherAttendancePeriod = 'day' | 'week' | 'month';

export interface TeacherAttendanceFilters {
  period: TeacherAttendancePeriod;
  date: string;
  teacherId: string;
  page: number;
  pageSize: number;
}

interface TeacherAttendanceRow {
  date: string;
  teacherName: string;
  circleName: string;
  lessonTopic: string | null;
  submittedAt: string | null;
}

export interface TeacherAttendanceReport {
  from: string;
  to: string;
  recorded: number;
  unrecorded: number;
  totalCount: number;
  items: TeacherAttendanceRow[];
}

@Injectable({ providedIn: 'root' })
export class TeacherAttendanceReportApi {
  private readonly http = inject(HttpClient);

  read(mosqueId: string, { teacherId, ...filters }: TeacherAttendanceFilters) {
    return this.http.get<TeacherAttendanceReport>(
      '/api/v1/mosques/' + encodeURIComponent(mosqueId) + '/teacher-attendance/report',
      { params: teacherId ? { ...filters, teacherId } : { ...filters } },
    );
  }
}
