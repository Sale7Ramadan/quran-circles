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
import { TeacherEditorComponent } from '../src/app/features/teachers/teacher-editor.component';
import { TeacherLinkComponent } from '../src/app/features/teachers/teacher-link.component';
import { TeacherDirectoryService } from '../src/app/features/teachers/teacher-directory.service';
import { Teacher } from '../src/app/features/teachers/teachers.models';

const teacher: Teacher = {
  id: 'teacher-a',
  userId: 'user-a',
  userName: 'teacher.a',
  fullName: 'معلم الاختبار',
  gender: 1,
  phoneNumber: '123',
  isActive: true,
  createdAt: '2026-12-01T00:00:00Z',
  updatedAt: null,
  version: 'stamp-a',
  membershipId: 'membership-a',
  joinedAt: '2026-12-01T00:00:00Z',
};
const path = '/api/v1/mosques/mosque-a/teachers';
const paged = (items: Teacher[] = [teacher]) => ({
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
  id: string | null = teacher.id,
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
  const child = createEnvironmentInjector([TeacherDirectoryService], root),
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
async function editor(f: Fixture, version: string | null = 'stamp-a') {
  const view = f.make(() => new TeacherEditorComponent());
  await tick();
  f.requests.expectOne(path + '/' + teacher.id).flush({ ...teacher, version });
  return view;
}
function fillNew(view: TeacherEditorComponent) {
  view.form.setValue({
    userName: 'new.teacher',
    fullName: ' معلم جديد ',
    phoneNumber: '',
    gender: 2,
    password: '  long teacher password 7  ',
  });
}

for (const role of ['Teacher', 'Guardian', 'Student'] as const) {
  test(`teachers issue no reads or writes for ${role}`, async () => {
    const f = fixture(role),
      view = f.make(() => new TeacherEditorComponent()),
      link = f.make(() => new TeacherLinkComponent());
    f.child.get(TeacherDirectoryService);
    await tick();
    fillNew(view);
    view.save();
    link.form.setValue({ userName: teacher.userName, relationshipConfirmed: true });
    link.link();
    assert.equal(view.scope(), null);
    f.requests.expectNone((r) => r.url.startsWith('/api/'));
  });
}
test('teachers require a selected mosque even for SuperAdmin', async () => {
  const f = fixture('SuperAdmin', null, false),
    view = f.make(() => new TeacherEditorComponent());
  const list = f.child.get(TeacherDirectoryService);
  await tick();
  fillNew(view);
  view.save();
  assert.equal(list.result(), null);
  assert.equal(view.ready(), false);
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('teacher list uses scoped server paging and sends explicit false/gender filters', async () => {
  const f = fixture('MosqueAdmin'),
    list = f.child.get(TeacherDirectoryService);
  await tick();
  const first = f.requests.expectOne((r) => r.url === path);
  assert.equal(first.request.params.get('pageSize'), '30');
  first.flush(paged());
  list.page(2, 50);
  f.requests
    .expectOne((r) => r.params.get('page') === '2')
    .flush({ ...paged(), page: 2, pageSize: 50, totalPages: 2 });
  list.filter({ isActive: false, gender: 2, sortBy: 'fullName', sortDirection: 'asc' });
  const filtered = f.requests.expectOne((r) => r.url === path);
  assert.equal(filtered.request.params.get('page'), '1');
  assert.equal(filtered.request.params.get('isActive'), 'false');
  assert.equal(filtered.request.params.get('gender'), '2');
  assert.equal(filtered.request.params.get('sortBy'), 'fullName');
  filtered.flush(paged([]));
  assert.equal(list.result()?.totalCount, 0);
});
test('invalid page sizes and overlong search cannot issue teacher requests', async () => {
  const f = fixture(),
    list = f.child.get(TeacherDirectoryService);
  await tick();
  f.requests.expectOne((r) => r.url === path).flush(paged());
  list.page(0);
  list.page(1, 101);
  list.page(1.5);
  list.filter({ search: 'a'.repeat(201) });
  f.requests.expectNone((r) => r.url === path);
});
test('a new teacher list read cancels the previous request and hides its rows', async () => {
  const f = fixture(),
    list = f.child.get(TeacherDirectoryService);
  await tick();
  const first = f.requests.expectOne((r) => r.url === path);
  list.filter({ gender: 1 });
  assert.equal(first.cancelled, true);
  const next = f.requests.expectOne((r) => r.url === path);
  next.flush(paged());
  list.reload();
  assert.equal(list.result(), null);
  f.requests.expectOne((r) => r.url === path).flush(paged([]));
});
test('mosque switch synchronously hides the teacher list and cancels the prior read', async () => {
  const f = fixture(),
    list = f.child.get(TeacherDirectoryService);
  await tick();
  const old = f.requests.expectOne((r) => r.url === path);
  f.switchMosque();
  assert.equal(list.result(), null);
  await tick();
  assert.equal(old.cancelled, true);
  f.requests.expectOne((r) => r.url === '/api/v1/mosques/mosque-b/teachers').flush(paged([]));
});
test('queued teacher search cannot run in another mosque', async () => {
  const f = fixture(),
    list = f.child.get(TeacherDirectoryService);
  await tick();
  f.requests.expectOne((r) => r.url === path).flush(paged());
  list.search.setValue('اسم خاص بالجامع أ');
  f.switchMosque();
  await tick();
  f.requests
    .expectOne((r) => r.url === '/api/v1/mosques/mosque-b/teachers' && !r.params.has('search'))
    .flush(paged([]));
  await new Promise((r) => setTimeout(r, 350));
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
  assert.equal(list.search.value, '');
});
test('teacher search is debounced and rate limiting cancels queued text without retry', async () => {
  const f = fixture(),
    list = f.child.get(TeacherDirectoryService);
  await tick();
  f.requests.expectOne((r) => r.url === path).flush(paged());
  list.search.setValue('قديم');
  list.search.setValue('جديد');
  await new Promise((r) => setTimeout(r, 350));
  const search = f.requests.expectOne((r) => r.params.get('search') === 'جديد');
  list.search.setValue('لا يُرسل');
  search.flush({}, { status: 429, statusText: 'Limited', headers: { 'Retry-After': '10' } });
  await tick();
  list.reload();
  list.filter({ gender: 2 });
  list.page(2);
  await new Promise((r) => setTimeout(r, 350));
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
  assert.equal(list.blocked(), true);
});
test('teacher list scope rejection clears selection and preserves a safe explanation', async () => {
  const f = fixture(),
    list = f.child.get(TeacherDirectoryService);
  await tick();
  f.requests.expectOne((r) => r.url === path).flush({}, { status: 404, statusText: 'Not Found' });
  await tick();
  assert.equal(f.context.selected(), null);
  assert.ok(list.scopeNotice());
  assert.equal(list.result(), null);
});
for (const version of ['stamp-a', null]) {
  test(`teacher PATCH preserves string/null stamp and sends only changed fields: ${version}`, async () => {
    const f = fixture('MosqueAdmin'),
      view = await editor(f, version);
    view.form.controls.phoneNumber.setValue('');
    view.save();
    const request = f.requests.expectOne(path + '/' + teacher.id);
    assert.equal(request.request.method, 'PATCH');
    assert.deepEqual(request.request.body, { version, phoneNumber: null });
    request.flush({ ...teacher, phoneNumber: null, version: 'new-stamp' });
    assert.equal(view.record()?.version, 'new-stamp');
  });
}
test('creating teacher sends profile fields and optional phone, preserves password spaces and clears the field', async () => {
  const f = fixture('MosqueAdmin', null),
    view = f.make(() => new TeacherEditorComponent());
  await tick();
  fillNew(view);
  view.save();
  const request = f.requests.expectOne(path);
  assert.equal(request.request.method, 'POST');
  assert.deepEqual(request.request.body, {
    userName: 'new.teacher',
    fullName: 'معلم جديد',
    gender: 2,
    phoneNumber: null,
    password: '  long teacher password 7  ',
  });
  assert.equal(view.form.controls.password.value, '');
  assert.equal(f.navigations.length, 0);
  request.flush(teacher, { status: 201, statusText: 'Created' });
  assert.deepEqual(f.navigations, [['/teachers', teacher.id]]);
});
test('teacher create validates gender, names and optional phone length before HTTP', async () => {
  const f = fixture('SuperAdmin', null),
    view = f.make(() => new TeacherEditorComponent());
  await tick();
  fillNew(view);
  view.form.controls.gender.setValue(null);
  view.save();
  view.form.controls.gender.setValue(1);
  view.form.controls.phoneNumber.setValue('1'.repeat(21));
  view.save();
  view.form.controls.phoneNumber.setValue('');
  view.form.controls.fullName.setValue(' ');
  view.save();
  f.requests.expectNone((r) => r.url === path);
});
test('uncertain teacher creation blocks another submission and never navigates', async () => {
  const f = fixture('SuperAdmin', null),
    view = f.make(() => new TeacherEditorComponent());
  await tick();
  fillNew(view);
  view.save();
  f.requests.expectOne(path).flush({}, { status: 503, statusText: 'Unavailable' });
  fillNew(view);
  view.save();
  view.reload();
  assert.equal(view.write.status().blocked, true);
  assert.equal(f.navigations.length, 0);
  f.requests.expectNone((r) => r.url === path);
});
test('teacher 409 retains original version and edits until explicit reload', async () => {
  const f = fixture(),
    view = await editor(f);
  view.form.controls.fullName.setValue('تعديل');
  view.save();
  f.requests.expectOne(path + '/' + teacher.id).flush({}, { status: 409, statusText: 'Conflict' });
  view.save();
  assert.equal(view.record()?.version, 'stamp-a');
  assert.equal(view.form.controls.fullName.value, 'تعديل');
  f.requests.expectNone((r) => r.url === path + '/' + teacher.id);
  view.reload();
  f.requests.expectOne(path + '/' + teacher.id).flush({ ...teacher, version: 'current' });
  assert.equal(view.write.status().blocked, false);
});
test('shared teacher account denial purges editable data without clearing a valid mosque', async () => {
  const f = fixture('MosqueAdmin'),
    view = await editor(f);
  view.form.controls.fullName.setValue('تعديل');
  view.save();
  f.requests.expectOne(path + '/' + teacher.id).flush({}, { status: 403, statusText: 'Forbidden' });
  assert.equal(view.record(), null);
  assert.equal(view.ready(), false);
  assert.equal(view.form.controls.fullName.value, '');
  assert.equal(f.context.selected()?.id, 'mosque-a');
  assert.equal(view.write.status().failure?.status, 403);
});
test('account activation requires confirmation and uses userId rather than teacherId', async () => {
  const f = fixture(),
    view = await editor(f);
  view.confirmAction();
  f.requests.expectNone((r) => r.method === 'POST');
  view.requestAction('toggle');
  view.confirmAction();
  const request = f.requests.expectOne('/api/v1/users/user-a/deactivate');
  assert.deepEqual(request.request.body, {});
  request.flush(null);
  f.requests.expectOne(path + '/' + teacher.id).flush({ ...teacher, isActive: false });
});
test('password reset targets userId, preserves spaces, clears the secret and reloads', async () => {
  const f = fixture(),
    view = await editor(f);
  view.password.setValue('  new teacher password 7  ');
  view.requestAction('reset-password');
  view.confirmAction();
  const request = f.requests.expectOne('/api/v1/users/user-a/reset-password');
  assert.deepEqual(request.request.body, { newPassword: '  new teacher password 7  ' });
  assert.equal(view.password.value, '');
  request.flush(null);
  f.requests.expectOne(path + '/' + teacher.id).flush(teacher);
});
test('ending membership sends its exact ID in DELETE body after explicit confirmation', async () => {
  const f = fixture('MosqueAdmin'),
    view = await editor(f);
  view.requestAction('end');
  view.cancelAction();
  view.confirmAction();
  f.requests.expectNone((r) => r.method === 'DELETE');
  view.requestAction('end');
  view.confirmAction();
  const request = f.requests.expectOne(path + '/' + teacher.id);
  assert.equal(request.request.method, 'DELETE');
  assert.deepEqual(request.request.body, { membershipId: 'membership-a' });
  request.flush(null);
  assert.deepEqual(f.navigations, [['/teachers']]);
  assert.equal(view.record(), null);
});
test('teacher 429 prevents writes, confirmations and reload', async () => {
  const f = fixture(),
    view = await editor(f);
  view.requestAction('toggle');
  view.confirmAction();
  f.requests
    .expectOne('/api/v1/users/user-a/deactivate')
    .flush({}, { status: 429, statusText: 'Limited', headers: { 'Retry-After': '10' } });
  view.reload();
  view.save();
  view.requestAction('end');
  view.confirmAction();
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('a mosque switch clears teacher editor/confirmation immediately and ignores late account writes', async () => {
  const f = fixture(),
    view = await editor(f);
  view.requestAction('toggle');
  view.confirmAction();
  const old = f.requests.expectOne('/api/v1/users/user-a/deactivate');
  f.switchMosque();
  assert.equal(view.record(), null);
  assert.equal(view.ready(), false);
  assert.equal(view.action(), null);
  old.flush(null);
  await tick();
  f.requests
    .expectOne('/api/v1/mosques/mosque-b/teachers/teacher-a')
    .flush({ ...teacher, membershipId: 'membership-b' });
  assert.equal(view.record()?.membershipId, 'membership-b');
  assert.equal(f.navigations.length, 0);
});
test('route changes cancel teacher reads and discard their pending action', async () => {
  const f = fixture(),
    view = f.make(() => new TeacherEditorComponent());
  await tick();
  const old = f.requests.expectOne(path + '/teacher-a');
  f.params.next(convertToParamMap({ id: 'teacher-b' }));
  await tick();
  assert.equal(old.cancelled, true);
  f.requests.expectOne(path + '/teacher-b').flush({ ...teacher, id: 'teacher-b' });
  assert.equal(view.action(), null);
});
test('account switch cannot navigate on late teacher creation response', async () => {
  const f = fixture('SuperAdmin', null),
    view = f.make(() => new TeacherEditorComponent());
  await tick();
  fillNew(view);
  view.save();
  const old = f.requests.expectOne(path);
  f.account.set({ ...f.account()!, userId: 'other', sessionId: 'other-session' });
  old.flush(teacher);
  assert.equal(view.ready(), false);
  assert.equal(f.navigations.length, 0);
  await tick();
});
test('link requires relationship confirmation and uses exact username without a global search', async () => {
  const f = fixture('MosqueAdmin'),
    view = f.make(() => new TeacherLinkComponent());
  await tick();
  view.form.setValue({ userName: teacher.userName, relationshipConfirmed: false });
  view.link();
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
  view.form.controls.relationshipConfirmed.setValue(true);
  view.link();
  const request = f.requests.expectOne(path + '/link');
  assert.deepEqual(request.request.body, {
    userName: teacher.userName,
    relationshipConfirmed: true,
  });
  request.flush(teacher, { status: 201, statusText: 'Created' });
  assert.deepEqual(f.navigations, [['/teachers', teacher.id]]);
});
test('link form from an old mosque cannot be submitted under a newly selected mosque', async () => {
  const f = fixture(),
    view = f.make(() => new TeacherLinkComponent());
  await tick();
  view.form.setValue({ userName: teacher.userName, relationshipConfirmed: true });
  f.switchMosque();
  view.link();
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
  await tick();
  assert.equal(view.form.controls.userName.value, '');
  assert.equal(view.form.controls.relationshipConfirmed.value, false);
});
test('late link success for an old mosque cannot navigate or publish its teacher', async () => {
  const f = fixture(),
    view = f.make(() => new TeacherLinkComponent());
  await tick();
  view.form.setValue({ userName: teacher.userName, relationshipConfirmed: true });
  view.link();
  const old = f.requests.expectOne(path + '/link');
  f.switchMosque();
  old.flush(teacher);
  await tick();
  assert.equal(f.navigations.length, 0);
});
test('duplicate or uncertain link blocks repeat requests without claiming success', async () => {
  const f = fixture(),
    view = f.make(() => new TeacherLinkComponent());
  await tick();
  view.form.setValue({ userName: teacher.userName, relationshipConfirmed: true });
  view.link();
  f.requests.expectOne(path + '/link').flush({}, { status: 409, statusText: 'Conflict' });
  view.link();
  assert.equal(view.write.status().blocked, true);
  assert.equal(f.navigations.length, 0);
  f.requests.expectNone((r) => r.url.startsWith('/api/'));
});
test('a photo waits for save and uses the profile version returned by PATCH', async () => {
  const f = fixture(),
    view = await editor(f);
  const file = new File(['sample'], 'test.png', { type: 'image/png' });
  view.imageChange.set(file);
  f.requests.expectNone((r) => r.method === 'PUT');
  view.form.controls.fullName.setValue('اسم جديد');
  view.save();
  const patch = f.requests.expectOne(path + '/' + teacher.id);
  assert.equal(patch.request.method, 'PATCH');
  patch.flush({ ...teacher, version: 'stamp-b' });
  const upload = f.requests.expectOne(path + '/' + teacher.id + '/photo');
  assert.equal(upload.request.method, 'PUT');
  assert.equal(upload.request.headers.get('X-Record-Version'), 'stamp-b');
  assert.equal(upload.request.body.get('file').name, 'test.png');
  upload.flush({ ...teacher, version: 'stamp-c', hasPhoto: true });
  assert.equal(view.record()?.version, 'stamp-c');
  assert.equal(view.imageChange(), null);
});
test('no photo is sent after changing to female on creation', async () => {
  const f = fixture('SuperAdmin', null),
    view = f.make(() => new TeacherEditorComponent());
  await tick();
  fillNew(view);
  view.imageChange.set(new File(['test'], 'old.png'));
  view.save();
  f.requests.expectOne(path).flush({ ...teacher, gender: 2 });
  f.requests.expectNone((r) => r.method === 'PUT');
});
test('photo upload stops if mosque changes during creation', async () => {
  const f = fixture('SuperAdmin', null),
    view = f.make(() => new TeacherEditorComponent());
  await tick();
  fillNew(view);
  view.form.controls.gender.setValue(1);
  view.imageChange.set(new File(['test'], 'old.png'));
  view.save();
  const pending = f.requests.expectOne(path);
  f.switchMosque();
  pending.flush(teacher);
  f.requests.expectNone((r) => r.method === 'PUT');
  assert.equal(view.imageChange(), null);
  assert.equal(f.navigations.length, 0);
});
test('a failed photo after creation opens the existing teacher and cannot duplicate the account', async () => {
  const f = fixture('SuperAdmin', null),
    view = f.make(() => new TeacherEditorComponent());
  await tick();
  fillNew(view);
  view.form.controls.gender.setValue(1);
  view.imageChange.set(new File(['test'], 'test.png'));
  view.save();
  f.requests.expectOne(path).flush(teacher);
  f.requests
    .expectOne(path + '/' + teacher.id + '/photo')
    .flush({}, { status: 415, statusText: 'Unsupported' });
  assert.deepEqual(f.navigations, [['/teachers', teacher.id]]);
  assert.equal(view.ready(), false);
  view.save();
  f.requests.expectNone((r) => r.method === 'POST');
});
