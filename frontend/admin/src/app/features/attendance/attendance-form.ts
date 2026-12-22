import { AttendanceChange, AttendanceRow } from './attendance.models';

export function damascusToday(now = new Date()) {
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'Asia/Damascus',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(now);
  return ['year', 'month', 'day']
    .map((type) => parts.find((p) => p.type === type)!.value)
    .join('-');
}
export function validAttendanceDate(value: string, today: string) {
  return (
    /^\d{4}-\d{2}-\d{2}$/.test(value) &&
    !value.startsWith('0000') &&
    Number.isFinite(Date.parse(value + 'T00:00:00Z')) &&
    new Date(value + 'T00:00:00Z').toISOString().slice(0, 10) === value &&
    value <= today
  );
}
export function nextDate(value: string) {
  const date = new Date(value + 'T00:00:00Z');
  date.setUTCDate(date.getUTCDate() + 1);
  return date.toISOString().slice(0, 10);
}
export interface AttendanceEdit {
  status: number | null;
  notes: string;
}
export function attendanceChanges(
  rows: AttendanceRow[],
  edits: AttendanceEdit[],
): AttendanceChange[] | null {
  if (rows.length !== edits.length) return null;
  const changes: AttendanceChange[] = [];
  for (let i = 0; i < rows.length; i++) {
    const row = rows[i],
      edit = edits[i],
      notes = edit.notes.trim() || null;
    if (row.status === edit.status && row.notes === notes) continue;
    if (
      !row.canWrite ||
      row.isClosed ||
      ![1, 2, 3].includes(edit.status!) ||
      edit.notes.length > 10000
    )
      return null;
    changes.push({
      studentId: row.studentId,
      status: edit.status as 1 | 2 | 3,
      notes,
      version: row.version,
    });
  }
  return changes;
}
