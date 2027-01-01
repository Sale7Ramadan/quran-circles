// Use the same calendar as attendance, even when the browser is in another time zone.
const calendar = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'Asia/Damascus',
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
});
export function studyDay(value?: string) {
  return calendar.format(value ? new Date(value) : new Date());
}
export function validStudyDay(day: string) {
  return (
    /^\d{4}-\d{2}-\d{2}$/.test(day) &&
    day >= '1900-01-01' &&
    day <= studyDay() &&
    Number.isFinite(Date.parse(day)) &&
    new Date(day).toISOString().slice(0, 10) === day
  );
}

export function studyInstant(day: string, previous?: string) {
  if (previous && studyDay(previous) === day) return previous;
  if (day === studyDay()) return previous ? new Date().toISOString() : undefined;
  // Include assignments starting later on the selected past day.
  return day + 'T23:59:59.999999+03:00';
}
