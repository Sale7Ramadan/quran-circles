import { Pipe, PipeTransform } from '@angular/core';

const dateFormatter = new Intl.DateTimeFormat('ar-SY-u-nu-latn', {
  timeZone: 'Asia/Damascus',
  day: 'numeric',
  month: 'long',
  year: 'numeric',
});
const timeFormatter = new Intl.DateTimeFormat('ar-SY-u-nu-latn', {
  timeZone: 'Asia/Damascus',
  hour: 'numeric',
  minute: '2-digit',
  hour12: true,
});

export function formatDamascusDate(value: string | null | undefined): string {
  if (!value) return '—';
  const dateOnly = /^\d{4}-\d{2}-\d{2}$/.test(value);
  const date = new Date(dateOnly ? value + 'T00:00:00Z' : value);
  if (!Number.isFinite(date.getTime())) return '—';
  const label = dateFormatter.format(date);
  return dateOnly ? label : label + ' · ' + timeFormatter.format(date);
}

export function formatScheduleTime(value: string | null | undefined): string {
  const parts = /^(\d{2}):(\d{2})(?::\d{2}(?:\.\d+)?)?$/.exec(value ?? '');
  if (!parts) return 'غير محدد';
  const hour = Number(parts[1]);
  return (hour % 12 || 12) + ':' + parts[2] + (hour < 12 ? ' ص' : ' م');
}

@Pipe({ name: 'damascusDate' })
export class DamascusDatePipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    return formatDamascusDate(value);
  }
}
