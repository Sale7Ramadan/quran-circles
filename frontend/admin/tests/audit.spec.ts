import assert from 'node:assert/strict';
import { test } from 'node:test';
import { actions, differences, localTime } from '../src/app/features/audit/audit-field-mapping';
import {
  AuditDetails,
  auditBase,
  initialFilters,
  queryParams,
} from '../src/app/features/audit/audit.models';

function detail(
  oldValues: AuditDetails['oldValues'],
  newValues: AuditDetails['newValues'],
  entityType = 'AttendanceRecord',
): AuditDetails {
  return {
    entry: {
      id: '999999999999999999',
      userId: 'actor',
      actorName: null,
      studentId: null,
      studentName: null,
      mosqueId: null,
      mosqueName: null,
      action: 59,
      entityType,
      entityId: 'item',
      createdAt: '2026-01-01T00:00:00Z',
    },
    oldValues,
    newValues,
  };
}
test('audit keeps changed, removed and added fields only', () => {
  const rows = differences(
    detail({ status: 2, notes: 'x', same: 0 }, { status: 1, same: 0, added: null }),
  );
  assert.deepEqual(
    rows.map((x) => [x.key, x.before, x.after]),
    [
      ['status', 'غائب', 'حاضر'],
      ['notes', 'x', '—'],
      ['added', '—', 'فارغ'],
    ],
  );
});
test('audit status is entity-specific and preserves unknown codes', () => {
  assert.equal(
    differences(detail(null, { status: 2 }, 'StudentMosqueMembership'))[0].after,
    'منتهية',
  );
  assert.equal(differences(detail(null, { status: 99 }))[0].after, '99');
  assert.equal(differences(detail({ isActive: false }, null))[0].before, 'موقوف');
});
test('audit ignores JSON property order but keeps array order', () => {
  assert.deepEqual(
    differences(detail({ items: [{ a: 1, b: 2 }] }, { items: [{ b: 2, a: 1 }] })),
    [],
  );
  assert.equal(differences(detail({ items: [1, 2] }, { items: [2, 1] })).length, 1);
  assert.deepEqual(differences(detail(null, null)), []);
});
test('audit never falls back to system for managers', () => {
  assert.equal(auditBase(false, null), null);
  assert.equal(auditBase(true, null), '/api/v1/audit-logs');
  assert.equal(auditBase(false, 'abc'), '/api/v1/mosques/abc/audit-logs');
  assert.deepEqual(
    queryParams(
      { ...initialFilters(), studentName: ' طالب ', actorName: ' ', action: '59' },
      1,
      20,
    ),
    { page: '1', pageSize: '20', studentName: 'طالب', action: '59' },
  );
});
test('audit labels and Damascus date rollover', () => {
  for (let i = 1; i <= 80; i++) assert.ok(actions[i], String(i));
  assert.match(localTime('2026-01-01T22:00:00Z'), /^2\D/);
});
