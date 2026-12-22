import '@angular/compiler';
import assert from 'node:assert/strict';
import { afterEach, test } from 'node:test';
import {
  ApplicationRef,
  EnvironmentInjector,
  Injector,
  createEnvironmentInjector,
  computed,
  provideZonelessChangeDetection,
  runInInjectionContext,
  signal,
  ɵINJECTOR_SCOPE,
} from '@angular/core';
import { provideHttpClient, withNoXsrfProtection } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { BehaviorSubject } from 'rxjs';
import { AuthService } from '../src/app/core/auth/auth.service';
import { AccessSession, AuthUser } from '../src/app/core/auth/auth.models';
import { MosqueContextService } from '../src/app/core/mosque-context.service';
import { CircleAttendanceComponent } from '../src/app/features/attendance/circle-attendance.component';
import { AttendanceBoard, AttendanceRow } from '../src/app/features/attendance/attendance.models';
import {
  attendanceChanges,
  damascusToday,
  nextDate,
  validAttendanceDate,
} from '../src/app/features/attendance/attendance-form';
const fixtures: {
  root: EnvironmentInjector;
  child: EnvironmentInjector;
  requests: HttpTestingController;
}[] = [];
function fixture(
  role: AuthUser['role'] = 'SuperAdmin',
  id: string | null = 'circle-a',
  withMosque = true,
) {
  const account = signal<AuthUser | null>({
    userId: 'actor',
    userName: 'admin',
    sessionId: 'session-a',
    role,
    scope: 'global',
  });
  const auth = {
    user: account.asReadonly(),
    isAdministrator: computed(() => ['SuperAdmin', 'MosqueAdmin'].includes(account()?.role ?? '')),
    snapshot: (): AccessSession | null =>
      account()
        ? {
            user: account()!,
            epoch: account()!.sessionId,
            token: 'access',
            expiresAt: Date.now() + 900_000,
          }
        : null,
  };
  const params = new BehaviorSubject(convertToParamMap(id ? { id } : {}));
  const navigations: unknown[] = [];
  const root = createEnvironmentInjector(
    [
      { provide: ɵINJECTOR_SCOPE, useValue: 'root' },
      provideZonelessChangeDetection(),
      provideHttpClient(withNoXsrfProtection()),
      provideHttpClientTesting(),
      { provide: AuthService, useValue: auth },
      {
        provide: ActivatedRoute,
        useValue: { paramMap: params.asObservable(), snapshot: { paramMap: params.value } },
      },
      {
        provide: Router,
        useValue: {
          navigate: async (value: unknown) => {
            navigations.push(value);
            return true;
          },
        },
      },
    ],
    Injector.NULL as EnvironmentInjector,
  );
  const child = createEnvironmentInjector([], root),
    context = root.get(MosqueContextService);
  if (withMosque && context.accountKey())
    context.select({ id: 'mosque-a', name: 'جامع أ', isActive: true }, context.accountKey()!);
  const f = {
    root,
    child,
    context,
    account,
    params,
    navigations,
    requests: root.get(HttpTestingController),
    make: <T>(factory: () => T) => runInInjectionContext(child, factory),
    switchMosque: () =>
      context.select({ id: 'mosque-b', name: 'جامع ب', isActive: true }, context.accountKey()!),
  };
  fixtures.push(f);
  return f;
}
type Fixture = ReturnType<typeof fixture>;
async function tick() {
  for (const f of fixtures) f.root.get(ApplicationRef).tick();
  await new Promise<void>((r) => setImmediate(r));
  for (const f of fixtures) f.root.get(ApplicationRef).tick();
}
afterEach(() => {
  for (const f of fixtures.splice(0)) {
    try {
      f.requests.verify({ ignoreCancelled: true });
    } finally {
      if (!f.child.destroyed) f.child.destroy();
      f.root.destroy();
    }
  }
});

const base = '/api/v1/mosques/mosque-a/circles/circle-a';
const first: AttendanceRow = {
  studentId: 'student-a',
  studentName: 'طالب أ',
  enrollmentId: 'enroll-a',
  recordId: null,
  status: null,
  notes: null,
  version: null,
  isClosed: false,
  canWrite: true,
};
function board(): AttendanceBoard {
  return {
    circleId: 'circle-a',
    circleName: 'حلقة أ',
    date: damascusToday(),
    timeZoneId: 'Asia/Damascus',
    session: null,
    teacherName: 'معلم أ',
    assignmentId: 'assignment-a',
    startTime: '08:00:00',
    endTime: '09:00:00',
    canWrite: true,
    writeBlockedReason: null,
    students: {
      items: [
        { ...first },
        {
          ...first,
          studentId: 'student-b',
          studentName: 'طالب ب',
          enrollmentId: 'enroll-b',
          recordId: 'record-b',
          version: 77,
          status: 1,
        },
      ],
      page: 1,
      pageSize: 30,
      totalCount: 2,
      totalPages: 1,
      hasNextPage: false,
      hasPreviousPage: false,
    },
  };
}
function flush(f: Fixture, data = board(), path = base) {
  f.requests.expectOne((r) => r.method === 'GET' && r.url === path + '/attendance').flush(data);
  f.requests
    .expectOne((r) => r.method === 'GET' && r.url === path + '/attendance/summary')
    .flush({ present: 1, absent: 0, excused: 0, recorded: 1, attendanceRate: 100 });
  f.requests
    .match((r) => r.method === 'GET' && r.url === path + '/sessions')
    .forEach((r) =>
      r.flush({
        items: [],
        page: 1,
        pageSize: 30,
        totalCount: 0,
        totalPages: 0,
        hasNextPage: false,
        hasPreviousPage: false,
      }),
    );
}
async function loaded(data = board()) {
  const f = fixture();
  const c = f.make(() => new CircleAttendanceComponent());
  await tick();
  flush(f, data);
  return { f, c };
}
test('Damascus day is independent of device timezone at UTC day boundary', () => {
  assert.equal(damascusToday(new Date('2026-12-21T22:30:00Z')), '2026-12-22');
  assert.equal(nextDate('2024-02-28'), '2024-02-29');
  assert.equal(nextDate('2026-12-31'), '2027-01-01');
});
test('attendance date rejects future impossible and non ISO days', () => {
  for (const date of ['2026-02-30', '0000-01-01', '22-12-2026', '2026-12-23'])
    assert.equal(validAttendanceDate(date, '2026-12-22'), false);
  assert.equal(validAttendanceDate('2026-12-22', '2026-12-22'), true);
});
test('partial mapping preserves original nullable version and omits unchanged students', () => {
  const rows = board().students.items;
  assert.deepEqual(
    attendanceChanges(rows, [
      { status: 2, notes: ' غياب ' },
      { status: 1, notes: '' },
    ]),
    [{ studentId: 'student-a', status: 2, notes: 'غياب', version: null }],
  );
  assert.deepEqual(
    attendanceChanges(rows, [
      { status: null, notes: '' },
      { status: 1, notes: ' نص ' },
    ]),
    [{ studentId: 'student-b', status: 1, notes: 'نص', version: 77 }],
  );
});
test('mapping rejects clearing recorded status changing closed rows and excessive notes', () => {
  const rows = board().students.items;
  assert.equal(
    attendanceChanges(rows, [
      { status: null, notes: '' },
      { status: null, notes: '' },
    ]),
    null,
  );
  rows[1].isClosed = true;
  assert.equal(
    attendanceChanges(rows, [
      { status: null, notes: '' },
      { status: 2, notes: '' },
    ]),
    null,
  );
  rows[1].isClosed = false;
  assert.equal(
    attendanceChanges(rows, [
      { status: null, notes: '' },
      { status: 1, notes: 'a'.repeat(10001) },
    ]),
    null,
  );
});
for (const role of ['Teacher', 'Guardian', 'Student'] as const)
  test('administrative attendance makes no request for ' + role, async () => {
    const f = fixture(role);
    f.make(() => new CircleAttendanceComponent());
    await tick();
    f.requests.expectNone(() => true);
  });
test('no mosque selection means no attendance request', async () => {
  const f = fixture('SuperAdmin', 'circle-a', false);
  f.make(() => new CircleAttendanceComponent());
  await tick();
  f.requests.expectNone(() => true);
});
test('loaded board saves only edited student with exact date and attribution left to server', async () => {
  const { f, c } = await loaded();
  assert.equal(c.canWrite(), true);
  c.rows.at(0).controls.status.setValue(2);
  c.save();
  const write = f.requests.expectOne((r) => r.method === 'PATCH');
  assert.equal(write.request.url, base + '/attendance');
  assert.equal(write.request.params.get('date'), c.date());
  assert.deepEqual(write.request.body, {
    students: [{ studentId: 'student-a', status: 2, notes: null, version: null }],
  });
  c.save();
  f.requests.expectNone((r) => r.method === 'PATCH');
  write.flush(null, { status: 204, statusText: 'No Content' });
  flush(f);
  assert.match(c.write.status().notice, /بنجاح/);
});
test('dirty edits prevent date and page changes until explicit cancel', async () => {
  const { f, c } = await loaded();
  const date = c.date();
  c.rows.at(0).controls.status.setValue(2);
  c.applyDate('2026-01-01');
  c.changePage({ page: 2, pageSize: 30 });
  assert.equal(c.date(), date);
  f.requests.expectNone(() => true);
  c.cancelEdits();
  assert.equal(c.hasChanges(), false);
  c.changePage({ page: 2, pageSize: 30 });
  const read = f.requests.expectOne((r) => r.url === base + '/attendance');
  assert.equal(read.request.params.get('page'), '2');
  read.flush(board());
  f.requests
    .expectOne((r) => r.url === base + '/attendance/summary')
    .flush({ present: 0, absent: 0, excused: 0, recorded: 0, attendanceRate: null });
});
test('409 preserves original versions blocks retry and requires explicit successful reload', async () => {
  const { f, c } = await loaded();
  c.rows.at(1).controls.status.setValue(2);
  c.save();
  const write = f.requests.expectOne((r) => r.method === 'PATCH');
  assert.equal(write.request.body.students[0].version, 77);
  write.flush({}, { status: 409, statusText: 'Conflict' });
  c.save();
  f.requests.expectNone(() => true);
  assert.equal(c.read.value()!.board.students.items[1].version, 77);
  assert.equal(c.write.status().blocked, true);
  c.reload();
  flush(f);
  assert.equal(c.write.status().blocked, false);
});
test('unknown write result never retries automatically or claims success', async () => {
  const { f, c } = await loaded();
  c.rows.at(0).controls.status.setValue(2);
  c.save();
  f.requests
    .expectOne((r) => r.method === 'PATCH')
    .flush(null, { status: 0, statusText: 'Network Error' });
  assert.equal(c.write.status().blocked, true);
  assert.equal(c.write.status().notice, '');
  c.save();
  f.requests.expectNone(() => true);
});
test('closed row and stopped board cannot write even if controls are changed directly', async () => {
  const data = board();
  data.students.items[1].canWrite = false;
  data.students.items[1].isClosed = true;
  const { f, c } = await loaded(data);
  c.rows.at(1).controls.status.setValue(2);
  c.save();
  f.requests.expectNone(() => true);
  c.cancelEdits();
  c.read.value.set({ ...c.read.value()!, board: { ...data, canWrite: false } });
  c.rows.at(0).controls.status.setValue(2);
  c.save();
  f.requests.expectNone(() => true);
});
test('delete requires confirmation and sends record id and original version', async () => {
  const { f, c } = await loaded();
  const row = c.read.value()!.board.students.items[1];
  c.confirmDelete();
  f.requests.expectNone(() => true);
  c.askDelete(row);
  assert.equal(c.deleting(), row);
  c.confirmDelete();
  const del = f.requests.expectOne((r) => r.method === 'DELETE');
  assert.equal(del.request.url, base + '/attendance/record-b');
  assert.deepEqual(del.request.body, { version: 77 });
  del.flush(null, { status: 204, statusText: 'No Content' });
  flush(f);
});
test('changing mosque clears data synchronously and ignores late write success', async () => {
  const { f, c } = await loaded();
  c.rows.at(0).controls.status.setValue(2);
  c.save();
  const write = f.requests.expectOne((r) => r.method === 'PATCH');
  f.switchMosque();
  assert.equal(c.read.value(), null);
  assert.equal(c.canWrite(), false);
  assert.equal(c.deleting(), null);
  write.flush(null, { status: 204, statusText: 'No Content' });
  await tick();
  flush(f, board(), '/api/v1/mosques/mosque-b/circles/circle-a');
  assert.equal(c.write.status().notice, '');
});
test('changing circle cancels pending board summary and session reads', async () => {
  const f = fixture(),
    c = f.make(() => new CircleAttendanceComponent());
  await tick();
  const pending = f.requests.match(() => true);
  f.params.next(convertToParamMap({ id: 'circle-b' }));
  assert.equal(c.canWrite(), false);
  await tick();
  for (const req of pending) assert.equal(req.cancelled, true);
  flush(f, board(), '/api/v1/mosques/mosque-a/circles/circle-b');
});
test('denied board removes old form and cancels confirmation', async () => {
  const { f, c } = await loaded();
  c.askDelete(c.read.value()!.board.students.items[1]);
  c.reload();
  f.requests
    .expectOne((r) => r.url === base + '/attendance')
    .flush({}, { status: 403, statusText: 'Forbidden' });
  f.requests.expectOne((r) => r.url === base + '/attendance/summary'); // cancelled sibling
  f.requests
    .expectOne((r) => r.url === base + '/sessions')
    .flush({
      items: [],
      page: 1,
      pageSize: 30,
      totalCount: 0,
      totalPages: 0,
      hasNextPage: false,
      hasPreviousPage: false,
    });
  assert.equal(c.read.value(), null);
  assert.equal(c.rows.length, 0);
  assert.equal(c.deleting(), null);
});
test('future date and invalid page do not start a request', async () => {
  const { f, c } = await loaded();
  c.applyDate('9999-12-31');
  c.changePage({ page: 0, pageSize: 30 });
  c.changePage({ page: 1, pageSize: 500 });
  f.requests.expectNone(() => true);
});

test('rate-limited save blocks reload and date changes without automatic retry', async () => {
  const { f, c } = await loaded();
  c.rows.at(0).controls.status.setValue(2);
  c.save();
  f.requests
    .expectOne((r) => r.method === 'PATCH')
    .flush({}, { status: 429, statusText: 'Too Many Requests', headers: { 'Retry-After': '120' } });
  const date = c.date();
  c.reload();
  c.applyDate('2026-01-01');
  c.save();
  assert.equal(c.date(), date);
  assert.equal(c.write.status().blocked, true);
  f.requests.expectNone(() => true);
});
test('role change hides attendance and prevents direct command calls immediately', async () => {
  const { f, c } = await loaded();
  c.askDelete(c.read.value()!.board.students.items[1]);
  f.account.update((a) => ({ ...a!, role: 'Guardian' }));
  assert.equal(c.read.value(), null);
  assert.equal(c.deleting(), null);
  assert.equal(c.canWrite(), false);
  c.save();
  c.confirmDelete();
  await tick();
  f.requests.expectNone(() => true);
});
