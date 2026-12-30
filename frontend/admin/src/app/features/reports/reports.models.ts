import { damascusToday, validAttendanceDate } from '../attendance/attendance-form';
import { Page } from '../../shared/scoped-read';

export const titles = {
  overview: 'نظرة عامة',
  circles: 'الحلقات',
  teachers: 'المعلمون',
  students: 'الطلاب',
  attendance: 'الحضور',
  recitations: 'التسميع',
  revisions: 'المراجعة',
  examinations: 'الاختبارات',
} as const;
export type ReportKind = keyof typeof titles;
export const dimensions = {
  circleId: 'الحلقة',
  teacherId: 'المعلم',
  studentId: 'الطالب',
  levelId: 'المستوى',
};
export type Dimension = keyof typeof dimensions;
export interface Option {
  id: string;
  name: string;
}
export interface ReportOptions {
  circles: Option[];
  teachers: Option[];
  students: Option[];
  levels: Option[];
}
export interface Filters {
  from: string;
  to: string;
  circleId: string;
  teacherId: string;
  studentId: string;
  levelId: string;
}
export interface ReportState {
  kind: ReportKind;
  filters: Filters;
  history: boolean;
  page: number;
  pageSize: number;
}
export interface ReportRow {
  id: string;
  cells: (string | number | null)[];
}
export interface ReportPage extends Page<ReportRow> {
  title: string;
  mosque: string;
  from: string;
  to: string;
  columns: string[];
  metrics: { label: string; value: number | null }[];
  note: string | null;
}
export function initial(today = damascusToday()): ReportState {
  return {
    kind: 'overview',
    page: 1,
    pageSize: 30,
    history: false,
    filters: {
      from: today.slice(0, 8) + '01',
      to: today,
      circleId: '',
      teacherId: '',
      studentId: '',
      levelId: '',
    },
  };
}
export function invalidPeriod({ from, to }: Filters, today = damascusToday()) {
  return (
    !validAttendanceDate(from, today) ||
    !validAttendanceDate(to, today) ||
    from < '1900-01-01' ||
    from > to ||
    Date.parse(to) - Date.parse(from) >= 366 * 86400000
  );
}
export function details(state: ReportState, id: string): ReportState {
  const byCircle = state.kind === 'overview' || state.kind === 'circles';
  const byTeacher = state.kind === 'teachers';
  const key = byCircle ? 'circleId' : byTeacher ? 'teacherId' : 'studentId';
  return {
    ...state,
    page: 1,
    kind: 'students',
    history: !byCircle && !byTeacher,
    filters: { ...state.filters, [key]: id },
  };
}
export function reportParams(state: ReportState, format?: 'pdf' | 'xlsx') {
  const params: Record<string, string> = {};
  for (const [name, value] of Object.entries(state.filters)) if (value) params[name] = value;
  if (state.history) params['history'] = 'true';
  if (format) params['format'] = format;
  else {
    params['page'] = String(state.page);
    params['pageSize'] = String(state.pageSize);
  }
  return params;
}
