import { Page } from '../../shared/scoped-read';

export interface AttendanceSession {
  id: string;
  circleId: string;
  assignmentId: string;
  sessionDate: string;
  startTime: string;
  endTime: string;
  createdAt: string;
}
export interface AttendanceRow {
  studentId: string;
  studentName: string;
  enrollmentId: string;
  recordId: string | null;
  status: 1 | 2 | 3 | null;
  notes: string | null;
  version: number | null;
  isClosed: boolean;
  canWrite: boolean;
}
export interface AttendanceBoard {
  circleId: string;
  circleName: string;
  date: string;
  timeZoneId: string;
  session: AttendanceSession | null;
  teacherName: string | null;
  assignmentId: string | null;
  startTime: string | null;
  endTime: string | null;
  canWrite: boolean;
  writeBlockedReason: string | null;
  students: Page<AttendanceRow>;
}
export interface AttendanceSummary {
  present: number;
  absent: number;
  excused: number;
  recorded: number;
  attendanceRate: number | null;
}
export interface AttendanceChange {
  studentId: string;
  status: 1 | 2 | 3;
  notes: string | null;
  version: number | null;
}
