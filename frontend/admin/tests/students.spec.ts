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
import { StudentEditorComponent } from '../src/app/features/students/student-editor.component';
import { StudentDirectoryService } from '../src/app/features/students/student-directory.service';
import { Student } from '../src/app/features/students/students.models';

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
  const child = createEnvironmentInjector([StudentDirectoryService], root),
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
async function editor(f: Fixture, value: Student = student, lookup = levels) {
  const view = f.make(() => new StudentEditorComponent());
  await tick();
  f.requests.expectOne(path + '/' + value.id).flush(value);
  f.requests.expectOne(educationPath).flush(lookup);
  return view;
}
async function freshEditor(f: Fixture) {
  const view = f.make(() => new StudentEditorComponent());
  await tick();
  f.requests.expectOne(educationPath).flush(levels);
  return view;
}
function fillNew(view: StudentEditorComponent) {
  view.form.setValue({
    userName: 'new.student',
    fullName: ' طالب جديد ',
    fatherName: ' أب ',
    motherName: ' أم ',
    birthYear: 2010,
    country: '',
    governorate: '',
    educationLevelId: 7,
    phoneNumber: '',
    gender: 2,
    password: '  long student password 7  ',
  });
}
async function directory(f: Fixture) {
  const list = f.child.get(StudentDirectoryService);
  await tick();
  f.requests.expectOne(educationPath).flush(levels);
  return list;
}
function flushEditorReload(f: Fixture, value: Student) {
  f.requests.expectOne(path + '/' + value.id).flush(value);
  f.requests.expectOne(educationPath).flush(levels);
}

for (const role of ['Teacher', 'Guardian', 'Student'] as const) {
  test(`student administration issues no requests for ${role}`, async () => {
    const f = fixture(role),
      view = f.make(() => new StudentEditorComponent());
    f.child.get(StudentDirectoryService);
    await tick();
    fillNew(view);
    view.save();
    view.requestAction('end');
    view.confirmAction();
    assert.equal(view.scope(), null);
    f.requests.expectNone((r) => r.url.startsWith('/api/'));
  });
}
test('students require a selected mosque including education lookup', async () => {
  const f = fixture('SuperAdmin', null, false),
    view = f.make(() => new StudentEditorComponent());
  f.child.get(StudentDirectoryService);
  await tick();
  fillNew(view);
  view.save();
  assert.equal(view.ready(), false);
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('student list preserves independent account and membership filters with server paging', async () => {
  const f = fixture('MosqueAdmin'),
    list = await directory(f);
  const first = f.requests.expectOne((r) => r.url === path);
  assert.equal(first.request.params.get('pageSize'), '30');
  assert.equal(first.request.params.has('status'), false);
  first.flush(paged());
  list.filter({
    isActive: false,
    status: 2,
    gender: 1,
    educationLevelId: 8,
    country: ' سوريا ',
    sortBy: 'fullName',
    sortDirection: 'asc',
  });
  const request = f.requests.expectOne((r) => r.url === path);
  assert.equal(request.request.params.get('isActive'), 'false');
  assert.equal(request.request.params.get('status'), '2');
  assert.equal(request.request.params.get('educationLevelId'), '8');
  assert.equal(request.request.params.get('country'), 'سوريا');
  assert.equal(request.request.params.get('gender'), '1');
  request.flush(paged());
  list.page(2, 50);
  f.requests
    .expectOne((r) => r.params.get('page') === '2' && r.params.get('pageSize') === '50')
    .flush({ ...paged(), page: 2, pageSize: 50, totalPages: 2 });
  list.filter({ status: 1 });
  f.requests
    .expectOne((r) => r.params.get('page') === '1' && r.params.get('status') === '1')
    .flush(paged([]));
});
test('invalid pages and overlong student filter text cannot issue HTTP', async () => {
  const f = fixture(),
    list = await directory(f);
  f.requests.expectOne((r) => r.url === path).flush(paged());
  list.page(0);
  list.page(1, 101);
  list.page(1.5);
  list.filter({ search: 'a'.repeat(201) });
  list.filter({ country: 'a'.repeat(101) });
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('student list cancels obsolete reads and hides previous rows', async () => {
  const f = fixture(),
    list = await directory(f);
  const old = f.requests.expectOne((r) => r.url === path);
  list.filter({ status: 2 });
  assert.equal(old.cancelled, true);
  f.requests.expectOne((r) => r.url === path).flush(paged());
  list.reload();
  assert.equal(list.result(), null);
  f.requests.expectOne((r) => r.url === path).flush(paged([]));
});
test('student queued name and country never run under another mosque', async () => {
  const f = fixture(),
    list = await directory(f);
  f.requests.expectOne((r) => r.url === path).flush(paged());
  list.search.setValue('طالب من أ');
  list.country.setValue('بلد من أ');
  f.switchMosque();
  assert.equal(list.result(), null);
  await tick();
  f.requests.expectOne(educationPath).flush(levels);
  f.requests
    .expectOne(
      (r) =>
        r.url === '/api/v1/mosques/mosque-b/students' &&
        !r.params.has('search') &&
        !r.params.has('country'),
    )
    .flush(paged([]));
  await new Promise((r) => setTimeout(r, 350));
  assert.equal(list.search.value, '');
  assert.equal(list.country.value, '');
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('name and country are debounced together and 429 cancels queued filter input', async () => {
  const f = fixture(),
    list = await directory(f);
  f.requests.expectOne((r) => r.url === path).flush(paged());
  list.search.setValue('طالب');
  list.country.setValue(' سوريا ');
  await new Promise((r) => setTimeout(r, 350));
  const request = f.requests.expectOne(
    (r) => r.params.get('search') === 'طالب' && r.params.get('country') === 'سوريا',
  );
  list.country.setValue('لن يرسل');
  request.flush({}, { status: 429, statusText: 'Limited', headers: { 'Retry-After': '10' } });
  await tick();
  list.reload();
  list.page(2);
  await new Promise((r) => setTimeout(r, 350));
  assert.equal(list.country.value, 'سوريا');
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('education options failure does not invent choices or prevent student list read', async () => {
  const f = fixture(),
    list = f.child.get(StudentDirectoryService);
  await tick();
  f.requests
    .expectOne(educationPath)
    .flush({}, { status: 429, statusText: 'Limited', headers: { 'Retry-After': '10' } });
  f.requests.expectOne((r) => r.url === path).flush(paged());
  assert.equal(list.result()?.totalCount, 1);
  assert.deepEqual(list.educationLevels(), []);
  list.reloadLevels();
  f.requests.expectNone(educationPath);
});
test('student list scope denial clears selection and retains a safe explanation', async () => {
  const f = fixture(),
    list = await directory(f);
  f.requests.expectOne((r) => r.url === path).flush({}, { status: 404, statusText: 'Not Found' });
  await tick();
  assert.equal(f.context.selected(), null);
  assert.ok(list.scopeNotice());
  assert.equal(list.result(), null);
});
test('student creation sends required profile fields with null optionals and clears password', async () => {
  const f = fixture('MosqueAdmin', null),
    view = await freshEditor(f);
  fillNew(view);
  view.save();
  const request = f.requests.expectOne(path);
  assert.equal(request.request.method, 'POST');
  assert.deepEqual(request.request.body, {
    fullName: 'طالب جديد',
    fatherName: 'أب',
    motherName: 'أم',
    userName: 'new.student',
    birthYear: 2010,
    country: null,
    governorate: null,
    phoneNumber: null,
    educationLevelId: 7,
    gender: 2,
    password: '  long student password 7  ',
  });
  assert.equal(view.form.controls.password.value, '');
  assert.equal(f.navigations.length, 0);
  request.flush(student, { status: 201, statusText: 'Created' });
  assert.deepEqual(f.navigations, [['/students', student.id]]);
});
test('student birth year accepts the UTC current year without a minimum age', async () => {
  const f = fixture('SuperAdmin', null),
    view = await freshEditor(f);
  fillNew(view);
  view.form.controls.birthYear.setValue(new Date().getUTCFullYear());
  view.save();
  const request = f.requests.expectOne(path);
  assert.equal(request.request.body.birthYear, new Date().getUTCFullYear());
  request.flush(student);
});
test('birth year bounds, required parent names and country/phone limits reject before HTTP', async () => {
  const f = fixture('SuperAdmin', null),
    view = await freshEditor(f);
  fillNew(view);
  for (const value of [1899, new Date().getUTCFullYear() + 1, 2000.5]) {
    view.form.controls.birthYear.setValue(value);
    view.save();
  }
  view.form.controls.birthYear.setValue(1900);
  view.form.controls.fatherName.setValue(' ');
  view.save();
  view.form.controls.fatherName.setValue('أب');
  view.form.controls.motherName.setValue('a'.repeat(101));
  view.save();
  view.form.controls.motherName.setValue('أم');
  view.form.controls.country.setValue('a'.repeat(101));
  view.save();
  view.form.controls.country.setValue('');
  view.form.controls.phoneNumber.setValue('1'.repeat(21));
  view.save();
  f.requests.expectNone((r) => r.url === path);
});
test('inactive education cannot be selected for a new student', async () => {
  const f = fixture('SuperAdmin', null),
    view = await freshEditor(f);
  fillNew(view);
  view.form.controls.educationLevelId.setValue(8);
  view.save();
  assert.deepEqual(
    view.educationChoices().map((l) => l.id),
    [7],
  );
  assert.equal(view.form.controls.educationLevelId.invalid, true);
  f.requests.expectNone(path);
});
for (const version of ['stamp-a', null]) {
  test(`student PATCH retains ${version} and clears optional fields without other profile fields`, async () => {
    const f = fixture('MosqueAdmin'),
      view = await editor(f, { ...student, version });
    view.form.controls.country.setValue('');
    view.form.controls.phoneNumber.setValue('');
    view.save();
    const request = f.requests.expectOne(path + '/' + student.id);
    assert.equal(request.request.method, 'PATCH');
    assert.deepEqual(request.request.body, { version, country: null, phoneNumber: null });
    request.flush({ ...student, version: 'new', country: null, phoneNumber: null });
  });
}
test('existing inactive education can be retained while updating a parent name', async () => {
  const f = fixture(),
    value = {
      ...student,
      educationLevelId: 8,
      educationLevelName: 'موقوف',
      isEducationLevelActive: false,
    },
    view = await editor(f, value);
  assert.deepEqual(
    view.educationChoices().map((l) => l.id),
    [7, 8],
  );
  view.form.controls.motherName.setValue('اسم الأم المعدل');
  view.save();
  const request = f.requests.expectOne(path + '/' + student.id);
  assert.deepEqual(request.request.body, { version: 'stamp-a', motherName: 'اسم الأم المعدل' });
  request.flush({ ...value, motherName: 'اسم الأم المعدل' });
});
test('changing to inactive or missing education is rejected while retaining a valid current value', async () => {
  const f = fixture(),
    view = await editor(f);
  view.form.controls.educationLevelId.setValue(8);
  view.save();
  f.requests.expectNone(path + '/' + student.id);
  view.form.controls.educationLevelId.setValue(9);
  view.save();
  f.requests.expectNone(path + '/' + student.id);
  view.form.controls.educationLevelId.setValue(7);
  view.form.controls.birthYear.setValue(1900);
  view.save();
  const request = f.requests.expectOne(path + '/' + student.id);
  assert.deepEqual(request.request.body, { version: 'stamp-a', birthYear: 1900 });
  request.flush({ ...student, birthYear: 1900 });
});
test('ended membership is read-only for MosqueAdmin but may return with a new period', async () => {
  const f = fixture('MosqueAdmin'),
    ended: Student = { ...student, status: 2, endedAt: '2026-12-20T00:00:00Z' },
    view = await editor(f, ended);
  assert.equal(view.canManage(), false);
  view.form.controls.fullName.setValue('لن يحفظ');
  view.save();
  view.requestAction('toggle');
  view.confirmAction();
  view.requestAction('reset-password');
  view.confirmAction();
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
  view.requestAction('reactivate');
  view.confirmAction();
  const request = f.requests.expectOne(path + '/' + student.id + '/reactivate');
  assert.deepEqual(request.request.body, { membershipId: student.membershipId });
  request.flush(
    { ...student, membershipId: 'new-membership' },
    { status: 201, statusText: 'Created' },
  );
  assert.equal(view.record()?.membershipId, 'new-membership');
  assert.equal(view.canManage(), true);
});
test('SuperAdmin can edit and activate an ended student account', async () => {
  const f = fixture(),
    ended: Student = { ...student, status: 2, isActive: false, endedAt: '2026-12-20T00:00:00Z' },
    view = await editor(f, ended);
  assert.equal(view.canManage(), true);
  view.requestAction('reactivate');
  view.confirmAction();
  f.requests.expectNone((r) => r.method === 'POST');
  view.requestAction('toggle');
  view.confirmAction();
  f.requests.expectOne('/api/v1/users/user-a/activate').flush(null);
  flushEditorReload(f, { ...ended, isActive: true });
  view.form.controls.fullName.setValue('تعديل المدير');
  view.save();
  f.requests
    .expectOne(path + '/' + student.id)
    .flush({ ...ended, isActive: true, fullName: 'تعديل المدير' });
});
test('ending student membership requires confirmation and uses exact membershipId body', async () => {
  const f = fixture('MosqueAdmin'),
    view = await editor(f);
  view.requestAction('end');
  view.cancelAction();
  view.confirmAction();
  f.requests.expectNone((r) => r.method === 'DELETE');
  view.requestAction('end');
  view.confirmAction();
  const request = f.requests.expectOne(path + '/' + student.id);
  assert.equal(request.request.method, 'DELETE');
  assert.deepEqual(request.request.body, { membershipId: 'membership-a' });
  request.flush(null);
  flushEditorReload(f, { ...student, status: 2, endedAt: '2026-12-20T00:00:00Z' });
  assert.equal(view.record()?.isActive, true);
  assert.equal(view.canManage(), false);
});
test('reactivation conflict preserves the original membership and requires explicit reload', async () => {
  const f = fixture('MosqueAdmin'),
    ended: Student = { ...student, status: 2, endedAt: '2026-12-20T00:00:00Z' },
    view = await editor(f, ended);
  view.requestAction('reactivate');
  view.confirmAction();
  f.requests
    .expectOne(path + '/' + student.id + '/reactivate')
    .flush({}, { status: 409, statusText: 'Conflict' });
  view.requestAction('reactivate');
  view.confirmAction();
  assert.equal(view.record()?.membershipId, 'membership-a');
  f.requests.expectNone((r) => r.method === 'POST');
  view.reload();
  flushEditorReload(f, { ...student, membershipId: 'new-membership' });
  assert.equal(view.record()?.status, 1);
  assert.equal(view.write.status().blocked, false);
});
test('account commands use userId and reset clears the password without trimming', async () => {
  const f = fixture(),
    view = await editor(f);
  view.password.setValue('  new student password 7  ');
  view.requestAction('reset-password');
  view.confirmAction();
  const reset = f.requests.expectOne('/api/v1/users/user-a/reset-password');
  assert.deepEqual(reset.request.body, { newPassword: '  new student password 7  ' });
  assert.equal(view.password.value, '');
  reset.flush(null);
  flushEditorReload(f, student);
  view.requestAction('toggle');
  view.confirmAction();
  f.requests.expectOne('/api/v1/users/user-a/deactivate').flush(null);
  flushEditorReload(f, { ...student, isActive: false });
  assert.equal(view.record()?.status, 1);
});
test('student 409 keeps the original version and edits until a deliberate read', async () => {
  const f = fixture(),
    view = await editor(f);
  view.form.controls.fullName.setValue('تعديل');
  view.save();
  f.requests.expectOne(path + '/' + student.id).flush({}, { status: 409, statusText: 'Conflict' });
  view.save();
  assert.equal(view.record()?.version, 'stamp-a');
  assert.equal(view.form.controls.fullName.value, 'تعديل');
  f.requests.expectNone((r) => r.method === 'PATCH');
  view.reload();
  flushEditorReload(f, { ...student, version: 'current' });
  assert.equal(view.write.status().blocked, false);
});
test('uncertain student creation cannot be repeated by save or lookup reload', async () => {
  const f = fixture('SuperAdmin', null),
    view = await freshEditor(f);
  fillNew(view);
  view.save();
  f.requests.expectOne(path).flush({}, { status: 503, statusText: 'Unavailable' });
  fillNew(view);
  view.save();
  view.reload();
  assert.equal(view.write.status().blocked, true);
  assert.equal(f.navigations.length, 0);
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('student 429 blocks another command and reload without retries', async () => {
  const f = fixture(),
    view = await editor(f);
  view.requestAction('toggle');
  view.confirmAction();
  f.requests
    .expectOne('/api/v1/users/user-a/deactivate')
    .flush({}, { status: 429, statusText: 'Limited', headers: { 'Retry-After': '10' } });
  view.reload();
  view.requestAction('end');
  view.confirmAction();
  view.save();
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('student permission denial purges sensitive fields while retaining a valid selected mosque', async () => {
  const f = fixture('MosqueAdmin'),
    view = await editor(f);
  view.form.controls.motherName.setValue('تعديل');
  view.save();
  f.requests.expectOne(path + '/' + student.id).flush({}, { status: 403, statusText: 'Forbidden' });
  assert.equal(view.ready(), false);
  assert.equal(view.record(), null);
  assert.equal(view.form.controls.motherName.value, '');
  assert.equal(f.context.selected()?.id, 'mosque-a');
});
test('a scope switch cancels both student and education reads and conceals the old editor', async () => {
  const f = fixture(),
    view = f.make(() => new StudentEditorComponent());
  await tick();
  const old = f.requests.expectOne(path + '/student-a'),
    oldLevels = f.requests.expectOne(educationPath);
  f.switchMosque();
  assert.equal(view.record(), null);
  assert.equal(view.ready(), false);
  await tick();
  assert.equal(old.cancelled, true);
  assert.equal(oldLevels.cancelled, true);
  f.requests
    .expectOne('/api/v1/mosques/mosque-b/students/student-a')
    .flush({ ...student, mosqueId: 'mosque-b' });
  f.requests.expectOne(educationPath).flush(levels);
});
test('a late student write after mosque change cannot update the new record or navigate', async () => {
  const f = fixture(),
    view = await editor(f);
  view.form.controls.fullName.setValue('قديم');
  view.save();
  const old = f.requests.expectOne(path + '/student-a');
  f.switchMosque();
  old.flush({ ...student, fullName: 'قديم' });
  await tick();
  f.requests
    .expectOne('/api/v1/mosques/mosque-b/students/student-a')
    .flush({ ...student, mosqueId: 'mosque-b', fullName: 'جديد' });
  f.requests.expectOne(educationPath).flush(levels);
  assert.equal(view.record()?.fullName, 'جديد');
  assert.equal(f.navigations.length, 0);
});
test('late creation after account change cannot navigate or publish a previous student', async () => {
  const f = fixture('SuperAdmin', null),
    view = await freshEditor(f);
  fillNew(view);
  view.save();
  const old = f.requests.expectOne(path);
  f.account.set({ ...f.account()!, userId: 'other', sessionId: 'other-session' });
  old.flush(student);
  assert.equal(view.record(), null);
  assert.equal(view.ready(), false);
  assert.equal(f.navigations.length, 0);
  await tick();
});
test('changing education sends the new active integer ID without unrelated fields', async () => {
  const f = fixture(),
    view = await editor(f, student, [...levels, { ...levels[0]!, id: 9, name: 'متوسط' }]);
  view.form.controls.educationLevelId.setValue(9);
  view.save();
  const request = f.requests.expectOne(path + '/' + student.id);
  assert.deepEqual(request.request.body, { version: 'stamp-a', educationLevelId: 9 });
  request.flush({ ...student, educationLevelId: 9, educationLevelName: 'متوسط' });
});
test('changing the route cancels the previous student and lookup requests', async () => {
  const f = fixture(),
    view = f.make(() => new StudentEditorComponent());
  await tick();
  const old = f.requests.expectOne(path + '/student-a'),
    lookup = f.requests.expectOne(educationPath);
  f.params.next(convertToParamMap({ id: 'student-b' }));
  assert.equal(view.ready(), false);
  await tick();
  assert.equal(old.cancelled, true);
  assert.equal(lookup.cancelled, true);
  f.requests.expectOne(path + '/student-b').flush({ ...student, id: 'student-b' });
  f.requests.expectOne(educationPath).flush(levels);
});
test('failed education lookup never makes the student form ready and can be explicitly reloaded', async () => {
  const f = fixture('SuperAdmin', null),
    view = f.make(() => new StudentEditorComponent());
  await tick();
  f.requests.expectOne(educationPath).flush({}, { status: 500, statusText: 'Unavailable' });
  fillNew(view);
  view.save();
  assert.equal(view.ready(), false);
  f.requests.expectNone(path);
  view.reload();
  f.requests.expectOne(educationPath).flush(levels);
  assert.equal(view.ready(), true);
});

test('new student accepts a plain username and an eight-character password with a letter and digit', async () => {
  const f = fixture('MosqueAdmin', null);
  const view = await freshEditor(f);
  fillNew(view);
  view.form.controls.userName.setValue('ali');
  for (const password of ['12345678', 'abcdefgh', 'abc1234']) {
    view.form.controls.password.setValue(password);
    view.save();
    assert.equal(view.form.controls.password.invalid, true);
    f.requests.expectNone(path);
  }
  const password = 'مدرستي١٢';
  view.form.controls.password.setValue(password);
  view.save();
  const request = f.requests.expectOne(path);
  assert.equal(request.request.body.password, password);
  assert.equal(request.request.body.userName, 'ali');
  request.flush(
    { errors: { userName: ['اسم المستخدم مستخدم. اختر اسماً آخر.'] } },
    { status: 409, statusText: 'Conflict' },
  );
  assert.equal(
    view.write.status().failure?.fieldErrors['userName']?.[0],
    'اسم المستخدم مستخدم. اختر اسماً آخر.',
  );
  assert.equal(view.write.status().blocked, false);
});

test('a new student defaults to Syria and Raqqa and reuses the last saved Syrian governorate', async () => {
  const originalStorage = Object.getOwnPropertyDescriptor(globalThis, 'localStorage');
  const preferences = new Map<string, string>();
  Object.defineProperty(globalThis, 'localStorage', {
    configurable: true,
    value: {
      getItem: (key: string) => preferences.get(key) ?? null,
      setItem: (key: string, value: string) => preferences.set(key, value),
    },
  });

  try {
    const first = fixture('MosqueAdmin', null);
    const form = await freshEditor(first);
    assert.equal(form.form.controls.country.value, 'سوريا');
    assert.equal(form.form.controls.governorate.value, 'الرقة');
    assert.equal(form.showGovernorate(), true);
    fillNew(form);
    form.form.patchValue({ country: 'سوريا', governorate: 'حلب', password: 'password123' });
    form.save();
    const request = first.requests.expectOne(path);
    assert.equal(request.request.body.governorate, 'حلب');
    assert.equal(preferences.size, 0);
    request.flush({ ...student, governorate: 'حلب' }, { status: 201, statusText: 'Created' });

    const second = fixture('MosqueAdmin', null);
    const next = await freshEditor(second);
    assert.equal(next.form.controls.governorate.value, 'حلب');
    second.switchMosque();
    await tick();
    second.requests.expectOne(educationPath).flush(levels);
    assert.equal(next.form.controls.governorate.value, 'الرقة');
  } finally {
    if (originalStorage) Object.defineProperty(globalThis, 'localStorage', originalStorage);
    else Reflect.deleteProperty(globalThis, 'localStorage');
  }
});

test('changing an existing student to another country clears the Syrian governorate', async () => {
  const f = fixture();
  const view = await editor(f, { ...student, governorate: 'الرقة' });
  view.form.controls.country.setValue('لبنان');
  assert.equal(view.showGovernorate(), false);
  view.save();
  const request = f.requests.expectOne(path + '/' + student.id);
  assert.deepEqual(request.request.body, {
    version: 'stamp-a',
    country: 'لبنان',
    governorate: null,
  });
  request.flush({ ...student, country: 'لبنان', governorate: null });
  assert.equal(view.form.controls.governorate.value, '');
});
