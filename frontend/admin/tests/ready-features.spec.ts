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
import { HttpClient, provideHttpClient, withNoXsrfProtection } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { BehaviorSubject, Subject, of, throwError } from 'rxjs';
import { AuthService } from '../src/app/core/auth/auth.service';
import { AccessSession, AuthUser } from '../src/app/core/auth/auth.models';
import { MosqueContextService } from '../src/app/core/mosque-context.service';

import { Student } from '../src/app/features/students/students.models';
import { inject } from '@angular/core';
import { ScopedRead, bindSearch, mosqueScope } from '../src/app/shared/scoped-read';
import { GuardianChild } from '../src/app/features/guardians/guardians.models';
import { GuardianEditorComponent } from '../src/app/features/guardians/guardian-editor.component';
import { StudentGuardianComponent } from '../src/app/features/guardians/student-guardian.component';
import {
  CircleEditorComponent,
  validSchedules,
} from '../src/app/features/circles/circle-editor.component';
import { StudentEnrollmentsComponent } from '../src/app/features/enrollments/student-enrollments.component';
import { CircleRosterComponent } from '../src/app/features/enrollments/circle-roster.component';
import { TeacherCirclesComponent } from '../src/app/features/enrollments/teacher-circles.component';
import { EducationEditorComponent } from '../src/app/features/education/education-editor.component';
import { EducationListComponent } from '../src/app/features/education/education-list.component';
import {
  EducationKind,
  EducationRecord,
  Recitation,
  Revision,
  Homework,
} from '../src/app/features/education/education.models';
import {
  educationBody,
  instant,
  juzPages,
  kindValue,
  localInput,
  recordForm,
  validRange,
} from '../src/app/features/education/education-form';
import { FormControl } from '@angular/forms';
import { currentPick } from '../src/app/shared/paged-picker.component';

const student: Student = {
  id: 'student-a',
  userId: 'user-a',
  userName: 'student.a',
  fullName: 'طالب اختبار',
  fatherName: 'الأب',
  motherName: 'الأم',
  gender: 1,
  birthYear: 2010,
  country: 'سوريا',
  governorate: null,
  educationLevelId: 7,
  educationLevelName: 'ابتدائي',
  isEducationLevelActive: true,
  phoneNumber: '123',
  isActive: true,
  createdAt: '2026-12-01T00:00:00Z',
  updatedAt: null,
  version: 'stamp-a',
  membershipId: 'membership-a',
  mosqueId: 'mosque-a',
  status: 1,
  joinedAt: '2026-12-01T00:00:00Z',
  endedAt: null,
};
const levels = [
  {
    id: 7,
    name: 'ابتدائي',
    displayOrder: 1,
    isActive: true,
    createdAt: '2026-12-01T00:00:00Z',
    updatedAt: null,
    version: 5,
  },
  {
    id: 8,
    name: 'موقوف',
    displayOrder: 2,
    isActive: false,
    createdAt: '2026-12-01T00:00:00Z',
    updatedAt: null,
    version: 6,
  },
];
const educationPath = '/api/v1/education-levels';
const path = '/api/v1/mosques/mosque-a/students';
const paged = (items: Student[] = [student]) => ({
  items,
  page: 1,
  pageSize: 30,
  totalCount: items.length,
  totalPages: items.length ? 1 : 0,
  hasNextPage: false,
  hasPreviousPage: false,
});
const fixtures: {
  root: EnvironmentInjector;
  child: EnvironmentInjector;
  requests: HttpTestingController;
}[] = [];
function fixture(
  role: AuthUser['role'] = 'SuperAdmin',
  id: string | null = student.id,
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
      f.requests.verify();
    } finally {
      if (!f.child.destroyed) f.child.destroy();
      f.root.destroy();
    }
  }
});

const m = '/api/v1/mosques/mosque-a',
  cpath = m + '/circles/circle-a',
  gpath = m + '/guardians/guardian-a';
const guardian = {
  id: 'guardian-a',
  userId: 'guardian-user',
  userName: 'guardian.a',
  fullName: 'ولي اختبار',
  phoneNumber: '123',
  isActive: true,
  createdAt: '2026-12-01T00:00:00Z',
  updatedAt: null,
  version: 'guardian-stamp',
};
const child: GuardianChild = {
  id: student.id,
  linkId: 'link-a',
  linkedAt: '2026-12-01T00:00:00Z',
  fullName: student.fullName,
  gender: 1,
  birthYear: 2010,
  country: null,
  educationLevelName: 'ابتدائي',
  mosqueId: 'mosque-a',
  mosqueName: 'جامع أ',
  membershipId: 'membership-a',
  status: 1,
  circleId: null,
  circleName: null,
  isCircleActive: null,
};
const circle = {
  id: 'circle-a',
  mosqueId: 'mosque-a',
  name: 'حلقة أ',
  description: 'وصف',
  gender: 1 as const,
  levelId: 'level-a',
  isActive: true,
  createdAt: '2026-12-01T00:00:00Z',
  updatedAt: null,
  version: 9,
};
const circleLevels = [
  {
    id: 'level-a',
    mosqueId: 'mosque-a',
    name: 'أول',
    description: null,
    displayOrder: 0,
    isActive: true,
    createdAt: '2026-12-01T00:00:00Z',
    updatedAt: null,
    version: 4,
  },
];
const assignment = {
  id: 'assignment-a',
  teacherId: 'teacher-a',
  teacherMosqueId: 'teacher-membership-a',
  fullName: 'معلم',
  isAccountActive: true,
  assignedAt: '2026-12-01T00:00:00Z',
  endedAt: null,
};
const enrollment = {
  id: 'enrollment-a',
  studentId: student.id,
  membershipId: student.membershipId,
  mosqueId: 'mosque-a',
  mosqueName: 'جامع أ',
  circleId: circle.id,
  circleName: circle.name,
  isCircleActive: true,
  isMosqueActive: true,
  enrolledAt: '2026-12-01T00:00:00Z',
  endedAt: null,
};
const baseRecord = {
  id: 'record-a',
  studentId: student.id,
  studentName: student.fullName,
  mosqueId: 'mosque-a',
  circleId: circle.id,
  circleName: circle.name,
  enrollmentId: enrollment.id,
  assignmentId: assignment.id,
  teacherId: assignment.teacherId,
  teacherName: assignment.fullName,
  juzNumber: 1,
  fromPage: 1,
  toPage: 2,
  pageCount: 2,
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: null,
  isClosed: false,
  version: 21,
};
const records: Record<EducationKind, EducationRecord> = {
  recitations: {
    ...baseRecord,
    recitationAt: '2026-12-01T10:00:00.123456Z',
    rating: 2,
    memorizationText: 'حفظ',
    recitationText: 'تسميع',
    notes: 'ملاحظات',
  },
  revisions: {
    ...baseRecord,
    revisionAt: '2026-12-01T10:00:00.123456Z',
    rating: null,
    revisionText: 'مراجعة',
    notes: 'ملاحظات',
  },
  homeworks: { ...baseRecord, description: 'واجب', dueDate: '2026-12-20' },
};
function p<T>(items: T[]) {
  return {
    items,
    page: 1,
    pageSize: 30,
    totalCount: items.length,
    totalPages: items.length ? 1 : 0,
    hasNextPage: false,
    hasPreviousPage: false,
  };
}
async function guardianEditor(f: Fixture) {
  const view = f.make(() => new GuardianEditorComponent());
  await tick();
  f.requests.expectOne(gpath).flush(guardian);
  f.requests.expectOne(gpath + '/children?page=1&pageSize=30').flush(p([child]));
  return view;
}
async function circleEditor(f: Fixture, version = 9) {
  const view = f.make(() => new CircleEditorComponent());
  await tick();
  flushCircle(f, version);
  return view;
}
function flushCircle(f: Fixture, version = 9) {
  f.requests.expectOne(cpath).flush({ ...circle, version });
  f.requests.expectOne(m + '/circle-levels').flush(circleLevels);
  f.requests.expectOne(cpath + '/teacher').flush({ version, teacher: assignment });
  f.requests
    .expectOne(cpath + '/schedules')
    .flush({ version, items: [{ dayOfWeek: 0, startTime: '08:00:00', endTime: '09:00:00' }] });
  f.requests.expectOne(cpath + '/teacher-history?page=1&pageSize=30').flush(p([assignment]));
}
function flushEnrollment(f: Fixture, current: typeof enrollment | null = enrollment) {
  f.requests.expectOne(path + '/' + student.id).flush(student);
  f.requests
    .expectOne(path + '/' + student.id + '/enrollments/current')
    .flush({ enrollment: current });
  f.requests
    .expectOne(path + '/' + student.id + '/enrollments?page=1&pageSize=30')
    .flush(p(current ? [current] : []));
}
async function enrollmentEditor(f: Fixture, current: typeof enrollment | null = enrollment) {
  const view = f.make(() => new StudentEnrollmentsComponent());
  await tick();
  flushEnrollment(f, current);
  return view;
}
async function educationEditor(
  f: Fixture,
  kind: EducationKind = 'recitations',
  record: EducationRecord | null = records[kind],
  override: {
    student?: Partial<Student>;
    circle?: Partial<typeof circle>;
    assignment?: Partial<typeof assignment>;
    enrollment?: Partial<typeof enrollment>;
  } = {},
) {
  f.params.next(
    convertToParamMap({ id: student.id, kind, ...(record ? { recordId: record.id } : {}) }),
  );
  const view = f.make(() => new EducationEditorComponent());
  await tick();
  flushEducation(f, kind, record, override);
  return view;
}
function flushEducation(
  f: Fixture,
  kind: EducationKind,
  record: EducationRecord | null,
  override: {
    student?: Partial<Student>;
    circle?: Partial<typeof circle>;
    assignment?: Partial<typeof assignment>;
    enrollment?: Partial<typeof enrollment>;
  } = {},
) {
  if (record) f.requests.expectOne(`${path}/${student.id}/${kind}/${record.id}`).flush(record);
  f.requests.expectOne(path + '/' + student.id).flush({ ...student, ...override.student });
  f.requests
    .expectOne(path + '/' + student.id + '/enrollments/current')
    .flush({ enrollment: { ...enrollment, ...override.enrollment } });
  f.requests.expectOne(cpath).flush({ ...circle, ...override.circle });
  f.requests
    .expectOne(cpath + '/teacher')
    .flush({ version: 9, teacher: { ...assignment, ...override.assignment } });
}

test('read state clears synchronously on role change and cancels the former role request', async () => {
  const f = fixture();
  const state = f.make(() => {
    const scope = mosqueScope(),
      http = inject(HttpClient);
    return { scope, read: new ScopedRead(scope, () => http.get<{ secret: string }>('/probe')) };
  });
  await tick();
  const old = f.requests.expectOne('/probe');
  f.account.set({ ...f.account()!, role: 'MosqueAdmin' });
  assert.equal(state.read.value(), null);
  await tick();
  assert.equal(old.cancelled, true);
  f.requests.expectOne('/probe').flush({ secret: 'current' });
  assert.equal(state.read.value()?.secret, 'current');
});
test('read state does not start anonymously and cannot publish after logout', async () => {
  const f = fixture();
  const state = f.make(() => {
    const scope = mosqueScope(),
      http = inject(HttpClient);
    return new ScopedRead(scope, () => http.get<string>('/probe'));
  });
  await tick();
  const old = f.requests.expectOne('/probe');
  f.account.set(null);
  old.flush('old');
  assert.equal(state.value(), null);
  await tick();
  state.reload();
  f.requests.expectNone('/probe');
});
test('read rate limit blocks manual reload and queued search without automatic retry', async () => {
  const f = fixture();
  const state = f.make(() => {
    const scope = mosqueScope(),
      http = inject(HttpClient),
      search = new FormControl('', { nonNullable: true });
    let applied = '';
    const read = new ScopedRead(scope, () => http.get<string>('/probe'));
    bindSearch(
      search,
      scope,
      read.blocked,
      () => applied,
      (value) => {
        applied = value;
        read.reload();
      },
    );
    return { read, search };
  });
  await tick();
  state.search.setValue('private');
  f.requests
    .expectOne('/probe')
    .flush({}, { status: 429, statusText: 'Limited', headers: { 'Retry-After': '10' } });
  await tick();
  state.read.reload();
  await new Promise((r) => setTimeout(r, 350));
  f.requests.expectNone('/probe');
  assert.equal(state.search.value, '');
});
test('read handles synchronous transport errors and destruction cancels requests', async () => {
  const f = fixture();
  const failed = f.make(
    () =>
      new ScopedRead(mosqueScope(), () => {
        throw new Error('private transport detail');
        return of('');
      }),
  );
  await tick();
  assert.equal(failed.loading(), false);
  assert.equal(failed.failure()?.status, 0);
  const read = f.make(() => {
    const http = inject(HttpClient);
    return new ScopedRead(mosqueScope(), () => http.get<string>('/probe'));
  });
  await tick();
  const req = f.requests.expectOne('/probe');
  f.child.destroy();
  assert.equal(req.cancelled, true);
  assert.equal(read.loading(), true);
});
for (const role of ['Teacher', 'Guardian', 'Student'] as const) {
  test(`ready administration pages issue no HTTP for ${role}`, async () => {
    const f = fixture(role);
    f.params.next(convertToParamMap({ id: student.id, kind: 'recitations' }));
    f.make(() => new GuardianEditorComponent());
    f.make(() => new StudentGuardianComponent());
    f.make(() => new CircleEditorComponent());
    f.make(() => new StudentEnrollmentsComponent());
    f.make(() => new EducationEditorComponent());
    await tick();
    f.requests.expectNone((r) => r.url.startsWith('/api/'));
  });
}
test('guardian creation requires phone, chosen student and explicit relationship', async () => {
  const f = fixture('MosqueAdmin', null),
    view = f.make(() => new GuardianEditorComponent());
  await tick();
  view.form.setValue({
    fullName: 'ولي جديد',
    userName: 'new.guardian',
    phoneNumber: '',
    password: '  long password value 7  ',
    relationshipConfirmed: true,
  });
  view.student.set({ id: student.id, label: student.fullName });
  view.save();
  f.requests.expectNone(m + '/guardians');
  view.form.controls.phoneNumber.setValue('123');
  view.form.controls.relationshipConfirmed.setValue(false);
  view.save();
  f.requests.expectNone(m + '/guardians');
  view.form.controls.relationshipConfirmed.setValue(true);
  view.save();
  const req = f.requests.expectOne(m + '/guardians');
  assert.deepEqual(req.request.body, {
    fullName: 'ولي جديد',
    userName: 'new.guardian',
    phoneNumber: '123',
    password: '  long password value 7  ',
    studentId: student.id,
    relationshipConfirmed: true,
  });
  assert.equal(view.form.controls.password.value, '');
  req.flush({ id: 'link-a', studentId: student.id, linkedAt: '2026-12-01T00:00:00Z', guardian });
  assert.deepEqual(f.navigations, [['/guardians', guardian.id]]);
});
test('guardian student selector pages active memberships without requiring an active student account', async () => {
  const f = fixture('SuperAdmin', null),
    view = f.make(() => new GuardianEditorComponent());
  await tick();
  view.studentSource('اسم', 2, 50).subscribe();
  const req = f.requests.expectOne((r) => r.url === path);
  assert.equal(req.request.params.get('status'), '1');
  assert.equal(req.request.params.has('isActive'), false);
  assert.equal(req.request.params.get('page'), '2');
  req.flush(p([student]));
});
test('uncertain guardian creation blocks repeat and ignores late account changes', async () => {
  const f = fixture('SuperAdmin', null),
    view = f.make(() => new GuardianEditorComponent());
  await tick();
  view.form.setValue({
    fullName: 'ولي',
    userName: 'new.guardian',
    phoneNumber: '123',
    password: 'long password value 7',
    relationshipConfirmed: true,
  });
  view.student.set({ id: student.id, label: student.fullName });
  view.save();
  f.requests.expectOne(m + '/guardians').flush({}, { status: 503, statusText: 'Unavailable' });
  view.form.controls.password.setValue('another password value 7');
  view.save();
  view.reload();
  assert.equal(view.write.status().blocked, true);
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('guardian PATCH uses original text stamp and fields only; account commands use userId', async () => {
  const f = fixture('SuperAdmin', 'guardian-a'),
    view = await guardianEditor(f);
  view.form.controls.fullName.setValue('اسم معدل');
  view.save();
  const req = f.requests.expectOne(gpath);
  assert.deepEqual(req.request.body, { version: 'guardian-stamp', fullName: 'اسم معدل' });
  req.flush({ ...guardian, fullName: 'اسم معدل' });
  f.requests.expectOne(gpath).flush({ ...guardian, fullName: 'اسم معدل' });
  view.request('toggle');
  view.confirm();
  f.requests.expectOne('/api/v1/users/guardian-user/deactivate').flush(null);
  f.requests.expectOne(gpath).flush({ ...guardian, isActive: false });
  f.requests.expectOne(gpath + '/children?page=1&pageSize=30').flush(p([child]));
});
test('guardian child unlink targets exact student and link period after confirmation', async () => {
  const f = fixture('MosqueAdmin', 'guardian-a'),
    view = await guardianEditor(f);
  view.confirm();
  f.requests.expectNone((r) => r.method === 'DELETE');
  view.request(child);
  view.confirm();
  const req = f.requests.expectOne(`${path}/${student.id}/guardian`);
  assert.equal(req.request.method, 'DELETE');
  assert.deepEqual(req.request.body, { linkId: 'link-a' });
  req.flush(null);
  f.requests.expectOne(gpath).flush(guardian);
  f.requests.expectOne(gpath + '/children?page=1&pageSize=30').flush(p([]));
});
test('guardian conflict retains version and changed form until explicit reload', async () => {
  const f = fixture('SuperAdmin', 'guardian-a'),
    view = await guardianEditor(f);
  view.form.controls.phoneNumber.setValue('456');
  view.save();
  f.requests.expectOne(gpath).flush({}, { status: 409, statusText: 'Conflict' });
  view.save();
  assert.equal(view.read.value()?.guardian?.version, 'guardian-stamp');
  assert.equal(view.form.controls.phoneNumber.value, '456');
  f.requests.expectNone((r) => r.method === 'PATCH');
  view.reload();
  f.requests.expectOne(gpath).flush({ ...guardian, version: 'new' });
  f.requests.expectOne(gpath + '/children?page=1&pageSize=30').flush(p([child]));
  assert.equal(view.write.status().blocked, false);
});
test('guardian confirmation and sensitive form disappear synchronously on role change', async () => {
  const f = fixture('SuperAdmin', 'guardian-a'),
    view = await guardianEditor(f);
  view.request(child);
  f.account.set({ ...f.account()!, role: 'MosqueAdmin' });
  assert.equal(view.action(), null);
  assert.equal(view.read.value(), null);
  await tick();
  f.requests.expectOne(gpath).flush({}, { status: 403, statusText: 'Forbidden' });
  f.requests
    .expectOne(gpath + '/children?page=1&pageSize=30')
    .flush({}, { status: 403, statusText: 'Forbidden' });
  assert.equal(view.form.controls.phoneNumber.value, '');
});
test('student guardian missing link is an empty state; linking requires confirmation', async () => {
  const f = fixture(),
    view = f.make(() => new StudentGuardianComponent());
  await tick();
  f.requests.expectOne(path + '/' + student.id).flush(student);
  f.requests
    .expectOne(`${path}/${student.id}/guardian`)
    .flush({}, { status: 404, statusText: 'Not Found' });
  view.form.setValue({ userName: 'guardian.a', relationshipConfirmed: false });
  view.link();
  f.requests.expectNone((r) => r.method === 'POST');
  view.form.controls.relationshipConfirmed.setValue(true);
  view.link();
  const req = f.requests.expectOne(`${path}/${student.id}/guardian`);
  assert.deepEqual(req.request.body, { userName: 'guardian.a', relationshipConfirmed: true });
  req.flush({ id: 'link-a', guardian, studentId: student.id, linkedAt: '2026-12-01T00:00:00Z' });
  f.requests.expectOne(path + '/' + student.id).flush(student);
  f.requests
    .expectOne(`${path}/${student.id}/guardian`)
    .flush({ id: 'link-a', guardian, studentId: student.id, linkedAt: '2026-12-01T00:00:00Z' });
});
test('ended student membership cannot add a new guardian link', async () => {
  const f = fixture(),
    view = f.make(() => new StudentGuardianComponent());
  await tick();
  f.requests.expectOne(path + '/' + student.id).flush({ ...student, status: 2 });
  f.requests
    .expectOne(`${path}/${student.id}/guardian`)
    .flush({}, { status: 404, statusText: 'Not Found' });
  view.form.setValue({ userName: 'guardian.a', relationshipConfirmed: true });
  view.link();
  f.requests.expectNone((r) => r.method === 'POST');
});
test('circle read with mixed versions fails closed instead of combining snapshots', async () => {
  const f = fixture('SuperAdmin', 'circle-a'),
    view = f.make(() => new CircleEditorComponent());
  await tick();
  f.requests.expectOne(cpath).flush(circle);
  f.requests.expectOne(m + '/circle-levels').flush(circleLevels);
  f.requests.expectOne(cpath + '/teacher').flush({ version: 10, teacher: assignment });
  f.requests.expectOne(cpath + '/schedules').flush({ version: 9, items: [] });
  f.requests.expectOne(cpath + '/teacher-history?page=1&pageSize=30').flush(p([assignment]));
  assert.equal(view.read.value(), null);
  assert.equal(view.read.failure()?.status, 409);
  view.request('toggle');
  view.confirm();
  f.requests.expectNone((r) => r.method === 'POST');
});
test('circle creation starts stopped and sends optional level/null without invented status', async () => {
  const f = fixture('SuperAdmin', null),
    view = f.make(() => new CircleEditorComponent());
  await tick();
  f.requests.expectOne(m + '/circle-levels').flush(circleLevels);
  view.form.setValue({ name: 'حلقة جديدة', description: '', gender: 2, levelId: '' });
  view.save();
  const req = f.requests.expectOne(m + '/circles');
  assert.deepEqual(req.request.body, {
    name: 'حلقة جديدة',
    description: null,
    gender: 2,
    levelId: null,
    schedules: [],
  });
  req.flush({ ...circle, id: 'new-circle', isActive: false });
  assert.deepEqual(f.navigations, [['/circles', 'new-circle']]);
});
test('circle patch retains numeric version and sends changed data only', async () => {
  const f = fixture('SuperAdmin', 'circle-a'),
    view = await circleEditor(f);
  view.form.controls.description.setValue('');
  view.save();
  const req = f.requests.expectOne(cpath);
  assert.deepEqual(req.request.body, { version: 9, description: null });
  req.flush({ ...circle, description: null, version: 10 });
  f.requests.expectOne(cpath).flush({ ...circle, description: null, version: 10 });
  f.requests.expectOne(m + '/circle-levels').flush(circleLevels);
  f.requests.expectOne(cpath + '/teacher').flush({ version: 10, teacher: assignment });
  f.requests.expectOne(cpath + '/schedules').flush({ version: 10, items: [] });
});
test('circle teacher replacement sends teacher profile ID and original circle version', async () => {
  const f = fixture('MosqueAdmin', 'circle-a'),
    view = await circleEditor(f);
  view.teacher.set({ id: 'teacher-b', label: 'معلم ب' });
  view.request('assign');
  view.confirm();
  const req = f.requests.expectOne(cpath + '/teacher');
  assert.equal(req.request.method, 'PUT');
  assert.deepEqual(req.request.body, { version: 9, teacherId: 'teacher-b' });
  req.flush({ version: 10, teacher: assignment });
  flushCircle(f, 10);
});
test('circle teacher end and circle deletion carry numeric version in DELETE body', async () => {
  const f = fixture('SuperAdmin', 'circle-a'),
    view = await circleEditor(f);
  view.request('endTeacher');
  view.confirm();
  const req = f.requests.expectOne(cpath + '/teacher');
  assert.equal(req.request.method, 'DELETE');
  assert.deepEqual(req.request.body, { version: 9 });
  req.flush(null);
  flushCircle(f, 10);
  view.request('delete');
  view.confirm();
  const deletion = f.requests.expectOne(cpath);
  assert.deepEqual(deletion.request.body, { version: 10 });
  deletion.flush({}, { status: 409, statusText: 'History used' });
  assert.equal(view.read.value()?.circle?.version, 10);
  assert.equal(view.write.status().blocked, true);
});
test('weekly schedules validate unique Saturday-based days and true time ordering', () => {
  assert.equal(validSchedules([{ dayOfWeek: 0, startTime: '08:00', endTime: '08:00:00' }]), false);
  assert.equal(
    validSchedules([{ dayOfWeek: 0, startTime: '08:00:00.1', endTime: '08:00:00.2' }]),
    true,
  );
  assert.equal(validSchedules([{ dayOfWeek: 7, startTime: '08:00', endTime: '09:00' }]), false);
  assert.equal(
    validSchedules([
      { dayOfWeek: 0, startTime: '08:00', endTime: '09:00' },
      { dayOfWeek: 0, startTime: '10:00', endTime: '11:00' },
    ]),
    false,
  );
  assert.equal(validSchedules([]), true);
});
test('schedule inputs hide zero seconds and preserve meaningful seconds on save', async () => {
  const f = fixture('SuperAdmin', 'circle-a');
  const view = await circleEditor(f);
  assert.equal(view.scheduleRows.at(0).controls.startTime.value, '08:00');
  assert.equal(view.scheduleStep('08:00'), 60);
  view.addSchedule({ dayOfWeek: 1, startTime: '10:00:03.25', endTime: '11:00:00' });
  assert.equal(view.scheduleStep(view.scheduleRows.at(1).controls.startTime.value), 0.001);
  view.request('schedules');
  view.confirm();
  const request = f.requests.expectOne(cpath + '/schedules');
  assert.deepEqual(request.request.body, {
    version: 9,
    schedules: [
      { dayOfWeek: 0, startTime: '08:00:00', endTime: '09:00:00' },
      { dayOfWeek: 1, startTime: '10:00:03.25', endTime: '11:00:00' },
    ],
  });
  request.flush({}, { status: 409, statusText: 'Conflict' });
});
test('schedule save replaces full array and empty array requires confirmation', async () => {
  const f = fixture('SuperAdmin', 'circle-a'),
    view = await circleEditor(f);
  view.scheduleRows.clear();
  view.confirm();
  f.requests.expectNone((r) => r.method === 'PUT');
  view.request('schedules');
  view.confirm();
  const req = f.requests.expectOne(cpath + '/schedules');
  assert.deepEqual(req.request.body, { version: 9, schedules: [] });
  req.flush({ version: 10, items: [] });
  f.requests.expectOne(cpath).flush({ ...circle, version: 10, isActive: false });
  f.requests.expectOne(m + '/circle-levels').flush(circleLevels);
  f.requests.expectOne(cpath + '/teacher').flush({ version: 10, teacher: assignment });
  f.requests.expectOne(cpath + '/schedules').flush({ version: 10, items: [] });
});
test('enrollment transfer uses exact old enrollment and chosen target, never membership ID', async () => {
  const f = fixture('MosqueAdmin'),
    view = await enrollmentEditor(f);
  view.target.set({ id: 'circle-b', label: 'حلقة ب' });
  view.reason.setValue(' سبب ');
  view.request('transfer');
  view.confirm();
  const req = f.requests.expectOne(`${path}/${student.id}/transfer`);
  assert.deepEqual(req.request.body, {
    expectedEnrollmentId: 'enrollment-a',
    targetCircleId: 'circle-b',
    reason: 'سبب',
  });
  req.flush({ ...enrollment, id: 'new-enrollment', circleId: 'circle-b' });
  flushEnrollment(f);
});
test('enrollment end sends exact enrollment period in DELETE body', async () => {
  const f = fixture(),
    view = await enrollmentEditor(f);
  view.request('end');
  view.confirm();
  const req = f.requests.expectOne(`${path}/${student.id}/enrollments/current`);
  assert.deepEqual(req.request.body, { enrollmentId: 'enrollment-a' });
  req.flush(null);
  flushEnrollment(f, null);
});
test('enrollment creation requires active account and membership, and stale result cannot navigate', async () => {
  const f = fixture(),
    view = await enrollmentEditor(f, null);
  view.read.value.set({ student: { ...student, status: 2 }, current: { enrollment: null } });
  view.target.set({ id: 'circle-b', label: 'حلقة ب' });
  view.request('create');
  view.confirm();
  f.requests.expectNone((r) => r.method === 'POST');
  view.read.value.set({ student, current: { enrollment: null } });
  view.request('create');
  view.confirm();
  const req = f.requests.expectOne(`${path}/${student.id}/enrollments`);
  assert.deepEqual(req.request.body, { circleId: 'circle-b' });
  f.switchMosque();
  req.flush(enrollment);
  assert.equal(view.read.value(), null);
  await tick();
  f.requests.expectOne('/api/v1/mosques/mosque-b/students/' + student.id).flush(student);
  f.requests
    .expectOne('/api/v1/mosques/mosque-b/students/' + student.id + '/enrollments/current')
    .flush({ enrollment: null });
  f.requests
    .expectOne(
      '/api/v1/mosques/mosque-b/students/' + student.id + '/enrollments?page=1&pageSize=30',
    )
    .flush(p([]));
});
test('enrollment conflict never replaces the expected old period automatically', async () => {
  const f = fixture(),
    view = await enrollmentEditor(f);
  view.target.set({ id: 'circle-b', label: 'ب' });
  view.request('transfer');
  view.confirm();
  f.requests
    .expectOne(`${path}/${student.id}/transfer`)
    .flush({}, { status: 409, statusText: 'Conflict' });
  view.request('transfer');
  view.confirm();
  assert.equal(view.read.value()?.current.enrollment?.id, 'enrollment-a');
  f.requests.expectNone((r) => r.method === 'POST');
});
test('mushaf shared pages accepted for both adjacent juzs and full ranges stay bounded', () => {
  assert.equal(juzPages.length, 30);
  for (const [page, first, second] of [
    [62, 3, 4],
    [121, 6, 7],
    [201, 10, 11],
    [502, 25, 26],
  ]) {
    assert.equal(validRange(first!, page!, page!), true);
    assert.equal(validRange(second!, page!, page!), true);
  }
  assert.equal(validRange(1, 1, 22), false);
  assert.equal(validRange(1, 2, 1), false);
  assert.equal(validRange(31, 1, 1), false);
  assert.equal(validRange(1, 1.5, 2), false);
});
test('time conversion preserves original microseconds for untouched edited timestamps', () => {
  const r = records.recitations as Recitation,
    form = recordForm(r);
  assert.ok(instant(localInput(r.recitationAt)));
  assert.deepEqual(educationBody('recitations', { ...form, notes: '' }, r), {
    version: 21,
    notes: null,
  });
  assert.equal(kindValue('../../auth'), null);
});
for (const kind of ['recitations', 'revisions', 'homeworks'] as const) {
  test(`${kind}: new body contains only its allowed fields, without server identities`, async () => {
    const f = fixture(),
      view = await educationEditor(f, kind, null);
    if (kind === 'recitations') {
      view.save();
      f.requests.expectNone((r) => r.method === 'POST');
      view.form.controls.rating.setValue(3);
    }
    if (kind === 'revisions') view.form.controls.rating.setValue(2);
    view.form.controls.contentText.setValue(' نص ');
    view.form.controls.description.setValue(' وصف ');
    view.save();
    const req = f.requests.expectOne(`${path}/${student.id}/${kind}`);
    assert.equal(req.request.body.juzNumber, 1);
    assert.equal(req.request.body.version, undefined);
    assert.equal(req.request.body.enrollmentId, undefined);
    assert.equal(req.request.body.teacherId, undefined);
    if (kind === 'homeworks') {
      assert.deepEqual(req.request.body, {
        juzNumber: 1,
        fromPage: 1,
        toPage: 1,
        description: 'وصف',
        dueDate: null,
      });
    } else {
      if (kind === 'recitations') {
        assert.equal(req.request.body.rating, 3);
        assert.equal('memorizationText' in req.request.body, false);
        assert.equal('recitationText' in req.request.body, false);
      } else {
        assert.equal(req.request.body.revisionText, 'نص');
        assert.equal(req.request.body.rating, 2);
      }
      assert.equal(req.request.body.description, undefined);
    }
    req.flush(records[kind]);
    assert.deepEqual(f.navigations, [['/students', student.id, 'education', kind]]);
  });
  test(`${kind}: partial PATCH preserves numeric record version and clears optional text`, async () => {
    const f = fixture(),
      view = await educationEditor(f, kind);
    if (kind === 'homeworks') {
      view.form.controls.description.setValue('');
      view.form.controls.dueDate.setValue('');
    } else view.form.controls.notes.setValue('');
    view.save();
    const req = f.requests.expectOne(`${path}/${student.id}/${kind}/record-a`);
    assert.equal(req.request.method, 'PATCH');
    assert.deepEqual(
      req.request.body,
      kind === 'homeworks'
        ? { version: 21, description: null, dueDate: null }
        : { version: 21, notes: null },
    );
    req.flush(records[kind]);
  });
  test(`${kind}: deletion requires confirmation and keeps version in JSON body`, async () => {
    const f = fixture(),
      view = await educationEditor(f, kind);
    view.remove();
    f.requests.expectNone((r) => r.method === 'DELETE');
    view.askDelete();
    view.remove();
    const req = f.requests.expectOne(`${path}/${student.id}/${kind}/record-a`);
    assert.deepEqual(req.request.body, { version: 21 });
    req.flush(null);
    assert.deepEqual(f.navigations, [['/students', student.id, 'education', kind]]);
  });
  test(`${kind}: closed records are read-only even for SuperAdmin`, async () => {
    const f = fixture(),
      view = await educationEditor(f, kind, { ...records[kind], isClosed: true });
    view.save();
    view.askDelete();
    view.remove();
    assert.equal(view.canWrite(), false);
    f.requests.expectNone((r) => r.method !== 'GET');
  });
  test(`${kind}: prior teacher assignment or enrollment cannot be edited`, async () => {
    const f = fixture(),
      view = await educationEditor(f, kind, {
        ...records[kind],
        assignmentId: 'previous-assignment',
      });
    view.save();
    view.askDelete();
    view.remove();
    assert.equal(view.canWrite(), false);
    f.requests.expectNone((r) => r.method !== 'GET');
  });
  for (const inactive of ['student', 'membership', 'circle', 'teacher'] as const) {
    test(`${kind}: ${inactive} suspension prevents writes without changing closure`, async () => {
      const f = fixture();
      const override =
        inactive === 'student'
          ? { student: { isActive: false } }
          : inactive === 'membership'
            ? { student: { status: 2 as const } }
            : inactive === 'circle'
              ? { circle: { isActive: false } }
              : { assignment: { isAccountActive: false } };
      const view = await educationEditor(f, kind, records[kind], override);
      assert.equal(view.read.value()?.record?.isClosed, false);
      assert.equal(view.canWrite(), false);
      view.save();
      view.askDelete();
      view.remove();
      f.requests.expectNone((r) => r.method !== 'GET');
    });
  }
  test(`${kind}: conflict retains original version and does not resubmit`, async () => {
    const f = fixture(),
      view = await educationEditor(f, kind);
    view.save();
    f.requests
      .expectOne(`${path}/${student.id}/${kind}/record-a`)
      .flush({}, { status: 409, statusText: 'Conflict' });
    view.save();
    assert.equal(view.read.value()?.record?.version, 21);
    f.requests.expectNone((r) => r.method === 'PATCH');
    view.reload();
    flushEducation(f, kind, { ...records[kind], version: 22 });
    assert.equal(view.write.status().blocked, false);
  });
  test(`${kind}: unknown creation result cannot be replayed through reload`, async () => {
    const f = fixture(),
      view = await educationEditor(f, kind, null);
    if (kind === 'recitations') view.form.controls.rating.setValue(2);
    view.save();
    f.requests
      .expectOne(`${path}/${student.id}/${kind}`)
      .flush({}, { status: 503, statusText: 'Unavailable' });
    view.save();
    view.reload();
    assert.equal(view.write.status().blocked, true);
    f.requests.expectNone((r) => r.url.startsWith('/api/'));
  });
  test(`${kind}: 429 blocks deletion, saving and reread until retry deadline`, async () => {
    const f = fixture(),
      view = await educationEditor(f, kind);
    view.save();
    f.requests
      .expectOne(`${path}/${student.id}/${kind}/record-a`)
      .flush({}, { status: 429, statusText: 'Limited', headers: { 'Retry-After': '10' } });
    view.reload();
    view.save();
    view.askDelete();
    view.remove();
    f.requests.expectNone((r) => r.url.startsWith('/api/'));
  });
}
test('record range, future time and text limits fail validation before mutation', async () => {
  const f = fixture(),
    view = await educationEditor(f, 'recitations');
  view.form.controls.toPage.setValue(22);
  view.save();
  view.form.controls.toPage.setValue(2);
  view.form.controls.occurredAt.setValue(
    localInput(new Date(Date.now() + 86_400_000).toISOString()),
  );
  view.save();
  view.form.controls.occurredAt.setValue(recordForm(records.recitations).occurredAt);
  view.form.controls.notes.setValue('a'.repeat(10001));
  view.save();
  f.requests.expectNone((r) => r.method === 'PATCH');
});
test('homework due date remains date-only, accepts past and rejects invalid calendar date', async () => {
  const f = fixture(),
    view = await educationEditor(f, 'homeworks');
  view.form.controls.dueDate.setValue('2020-02-30');
  view.save();
  f.requests.expectNone((r) => r.method === 'PATCH');
  view.form.controls.dueDate.setValue('2020-02-29');
  view.save();
  const req = f.requests.expectOne(`${path}/${student.id}/homeworks/record-a`);
  assert.deepEqual(req.request.body, { version: 21, dueDate: '2020-02-29' });
  req.flush(records.homeworks);
});
test('historical educational record remains readable without current student-management metadata', async () => {
  const f = fixture();
  f.params.next(convertToParamMap({ id: student.id, kind: 'recitations', recordId: 'record-a' }));
  const view = f.make(() => new EducationEditorComponent());
  await tick();
  f.requests.expectOne(`${path}/${student.id}/recitations/record-a`).flush(records.recitations);
  f.requests
    .expectOne(path + '/' + student.id)
    .flush({}, { status: 404, statusText: 'Out of current scope' });
  f.requests
    .expectOne(path + '/' + student.id + '/enrollments/current')
    .flush({}, { status: 404, statusText: 'Out of current scope' });
  assert.equal(view.read.value()?.record?.id, 'record-a');
  assert.equal(view.canWrite(), false);
});
test('educational list and summary share explicit half-open instant filters, not pagination', async () => {
  const f = fixture();
  f.params.next(convertToParamMap({ id: student.id, kind: 'recitations' }));
  const view = f.make(() => new EducationListComponent());
  await tick();
  f.requests.expectOne(path + '/' + student.id).flush(student);
  f.requests
    .expectOne((r) => r.url === `${path}/${student.id}/recitations`)
    .flush(p([records.recitations]));
  f.requests.expectOne(`${path}/${student.id}/summary`).flush({
    studentId: student.id,
    mosqueId: 'mosque-a',
    recitations: { recordCount: 0, totalPages: 0, uniquePages: 0 },
    revisions: { recordCount: 0, totalPages: 0, uniquePages: 0 },
    homeworks: { recordCount: 0, totalPages: 0 },
  });
  view.filters.setValue({ fromDate: '2026-12-01T10:00', toDate: '2026-12-01T10:00' });
  view.apply();
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
  view.filters.setValue({ fromDate: '2026-12-01T10:00', toDate: '2026-12-02T10:00' });
  view.apply();
  f.requests.expectOne(path + '/' + student.id).flush(student);
  const list = f.requests.expectOne((r) => r.url === `${path}/${student.id}/recitations`);
  const summary = f.requests.expectOne((r) => r.url === `${path}/${student.id}/summary`);
  assert.equal(list.request.params.get('fromDate'), summary.request.params.get('fromDate'));
  assert.equal(summary.request.params.has('page'), false);
  list.flush(p([]));
  summary.flush({
    studentId: student.id,
    mosqueId: 'mosque-a',
    recitations: { recordCount: 0, totalPages: 0, uniquePages: 0 },
    revisions: { recordCount: 0, totalPages: 0, uniquePages: 0 },
    homeworks: { recordCount: 0, totalPages: 0 },
  });
});
test('late educational mutation cannot update a newly selected mosque', async () => {
  const f = fixture(),
    view = await educationEditor(f, 'recitations');
  view.save();
  const old = f.requests.expectOne(`${path}/${student.id}/recitations/record-a`);
  f.context.clear();
  old.flush(records.recitations);
  assert.equal(view.read.value(), null);
  assert.equal(view.canWrite(), false);
  await tick();
  assert.equal(f.navigations.length, 0);
});
test('unsupported education kind starts no request', async () => {
  const f = fixture();
  f.params.next(convertToParamMap({ id: student.id, kind: 'unknown' }));
  const view = f.make(() => new EducationEditorComponent());
  await tick();
  assert.equal(view.owner(), null);
  view.save();
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('picker selection is rejected after account, role, mosque or resource scope changes', () => {
  const selected = {
    id: 'student-a',
    label: 'طالب',
    scope: 'session:user:SuperAdmin:mosque-a:guardian-a',
  };
  assert.equal(currentPick(selected, selected.scope), true);
  assert.equal(currentPick(selected, null), false);
  for (const scope of [
    'other:user:SuperAdmin:mosque-a:guardian-a',
    'session:user:MosqueAdmin:mosque-a:guardian-a',
    'session:user:SuperAdmin:mosque-b:guardian-a',
    'session:user:SuperAdmin:mosque-a:guardian-b',
  ])
    assert.equal(currentPick(selected, scope), false);
});
