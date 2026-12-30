import '@angular/compiler';
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { damascusToday } from '../src/app/features/attendance/attendance-form';
import {
  details,
  initial,
  invalidPeriod,
  reportParams,
} from '../src/app/features/reports/reports.models';

test('the current month begins at Damascus midnight', () => {
  const { filters } = initial(damascusToday(new Date('2026-01-31T21:01:00Z')));
  assert.equal(filters.from, '2026-02-01');
  assert.equal(filters.to, filters.from);
});
test('one full leap year is allowed inclusive', () => {
  const filters = { ...initial().filters, from: '2024-01-01', to: '2024-12-31' };
  assert.equal(invalidPeriod(filters, '2025-01-01'), false);
  assert.equal(invalidPeriod({ ...filters, to: '2025-01-01' }, '2025-01-01'), true);
});
test('no reversed, missing, impossible, or future dates', () => {
  const filters = initial('2026-03-18').filters;
  for (const from of ['', '2026-02-29', '2026-03-19', '1899-12-31'])
    assert.equal(invalidPeriod({ ...filters, from }, filters.to), true);
  assert.equal(invalidPeriod({ ...filters, to: '2026-03-19' }, filters.to), true);
});
test('circle then student preserves previous page and level for back navigation', () => {
  const root = initial();
  root.page = 2;
  root.filters.levelId = 'level';
  const students = details(root, 'circle');
  const history = details(students, 'student');
  assert.equal(students.history, false);
  assert.equal(students.kind, 'students');
  assert.equal(history.history, true);
  assert.equal(history.page, 1);
  assert.equal(history.filters.circleId, 'circle');
  assert.equal(history.filters.levelId, 'level');
  assert.equal(root.page, 2);
  assert.equal(root.filters.circleId, '');
  assert.equal(students.filters.studentId, '');
});
test('teacher scope survives drilldown and export omits pagination only', () => {
  const state = details(details({ ...initial('2026-04-06'), kind: 'teachers' }, 't'), 's');
  state.page = 4;
  const expected = {
    teacherId: 't',
    studentId: 's',
    from: '2026-04-01',
    to: '2026-04-06',
    history: 'true',
  };
  assert.deepEqual(reportParams(state), { ...expected, page: '4', pageSize: '30' });
  for (const format of ['pdf', 'xlsx'] as const)
    assert.deepEqual(reportParams(state, format), { ...expected, format });
});
test('individual activity tabs open student history', () => {
  for (const kind of ['attendance', 'recitations', 'examinations', 'revisions'] as const) {
    const history = details({ ...initial(), kind }, 'student');
    assert.equal(history.filters.studentId, 'student');
    assert.equal(history.history, true);
  }
});
