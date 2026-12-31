export interface AuditRow {
  id: string;
  userId: string;
  actorName: string | null;
  studentId: string | null;
  studentName: string | null;
  mosqueId: string | null;
  mosqueName: string | null;
  action: number;
  entityType: string;
  entityId: string;
  createdAt: string;
}
export interface AuditDetails {
  entry: AuditRow;
  oldValues: Record<string, unknown> | null;
  newValues: Record<string, unknown> | null;
}
export function initialFilters() {
  return { actorName: '', studentName: '', action: '', fromDate: '', toDate: '' };
}
export type AuditFilters = ReturnType<typeof initialFilters>;
export function queryParams(filters: AuditFilters, page: number, pageSize: number) {
  const params: Record<string, string> = { page: String(page), pageSize: String(pageSize) };
  for (const [name, value] of Object.entries(filters))
    if (value.trim()) params[name] = value.trim();
  return params;
}
export function auditBase(superAdmin: boolean, mosqueId: string | null) {
  if (mosqueId) return '/api/v1/mosques/' + encodeURIComponent(mosqueId) + '/audit-logs';
  return superAdmin ? '/api/v1/audit-logs' : null;
}
