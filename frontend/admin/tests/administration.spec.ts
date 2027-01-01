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
import { HttpErrorResponse, provideHttpClient, withNoXsrfProtection } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { BehaviorSubject, Subject } from 'rxjs';
import { AuthService } from '../src/app/core/auth/auth.service';
import { AccessSession, AuthUser, AuthRetryRequiredError } from '../src/app/core/auth/auth.models';
import { MosqueContextService } from '../src/app/core/mosque-context.service';
import { superAdministratorGuard } from '../src/app/core/auth/auth.guards';
import { WriteOperation } from '../src/app/shared/write-operation';
import { MosqueEditorComponent } from '../src/app/features/mosques/mosque-editor/mosque-editor.component';
import { MosqueAdminEditorComponent } from '../src/app/features/mosque-admins/mosque-admin-editor.component';
import { MosqueAssignmentsComponent } from '../src/app/features/mosque-admins/mosque-assignments.component';
import { MosqueAdminDirectoryService } from '../src/app/features/mosque-admins/mosque-admin-directory.service';

const fixtures: {
  root: EnvironmentInjector;
  child: EnvironmentInjector;
  requests: HttpTestingController;
}[] = [];
const mosque = {
  id: 'mosque-a',
  name: 'جامع الاختبار',
  description: null,
  address: 'عنوان',
  phoneNumber: null,
  isActive: true,
  createdAt: '2026-12-01T00:00:00Z',
  updatedAt: null,
  version: 7,
};
const manager = {
  id: 'manager-a',
  userName: 'manager.a',
  phoneNumber: '123',
  isActive: true,
  createdAt: '2026-12-01T00:00:00Z',
  updatedAt: null,
  version: 'stamp-a' as string | null,
};
const paged = (items: unknown[]) => ({
  items,
  page: 1,
  pageSize: 30,
  totalCount: items.length,
  totalPages: items.length ? 1 : 0,
  hasNextPage: false,
  hasPreviousPage: false,
});
function fixture(role: AuthUser['role'] = 'SuperAdmin', id: string | null = 'mosque-a') {
  const account = signal<AuthUser | null>({
    userId: 'actor',
    userName: 'admin',
    sessionId: 'session-a',
    scope: 'global',
    role,
  });
  const auth = {
    user: account.asReadonly(),
    isAdministrator: computed(() => ['SuperAdmin', 'MosqueAdmin'].includes(account()?.role ?? '')),
    initialize: async () => {},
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
          parseUrl: (url: string) => url,
        },
      },
    ],
    Injector.NULL as EnvironmentInjector,
  );
  const child = createEnvironmentInjector([MosqueAdminDirectoryService], root);
  const f = {
    root,
    child,
    account,
    params,
    navigations,
    requests: root.get(HttpTestingController),
    context: root.get(MosqueContextService),
    make: <T>(factory: () => T) => runInInjectionContext(child, factory),
    switchAccount: () => account.set({ ...account()!, userId: 'other', sessionId: 'session-b' }),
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
      f.child.destroy();
      f.root.destroy();
    }
  }
});
async function mosqueEditor(f: Fixture) {
  const view = f.make(() => new MosqueEditorComponent());
  await tick();
  f.requests.expectOne('/api/v1/mosques/mosque-a').flush(mosque);
  return view;
}
async function adminEditor(f: Fixture, version: string | null = 'stamp-a') {
  const view = f.make(() => new MosqueAdminEditorComponent());
  await tick();
  f.requests.expectOne('/api/v1/mosque-admins/manager-a').flush({ ...manager, version });
  return view;
}
async function assignments(f: Fixture) {
  const view = f.make(() => new MosqueAssignmentsComponent());
  Object.defineProperty(view, 'mosqueId', { value: signal('mosque-a') });
  await tick();
  if (f.account()?.role === 'SuperAdmin')
    f.requests.expectOne((r) => r.url === '/api/v1/mosque-admins').flush(paged([manager]));
  f.requests
    .expectOne((r) => r.url === '/api/v1/mosques/mosque-a/admins')
    .flush(
      paged([
        {
          id: 'assignment-old',
          userId: manager.id,
          userName: manager.userName,
          isAccountActive: true,
          assignedAt: '2026-12-01T00:00:00Z',
        },
      ]),
    );
  return view;
}

for (const role of ['SuperAdmin', 'MosqueAdmin', 'Teacher', 'Guardian', 'Student'] as const)
  test('SuperAdmin-only guard: ' + role, async () => {
    const f = fixture(role);
    assert.equal(
      await runInInjectionContext(f.child, () => superAdministratorGuard({}, [])),
      role === 'SuperAdmin' ? true : '/forbidden',
    );
  });
test('anonymous SuperAdmin guard redirects to login', async () => {
  const f = fixture();
  f.account.set(null);
  assert.equal(
    await runInInjectionContext(f.child, () => superAdministratorGuard({}, [])),
    '/login',
  );
});

test('mosque patch sends numeric version and changed fields only; null clears an optional field', async () => {
  const f = fixture();
  const view = await mosqueEditor(f);
  view.form.controls.address.setValue('');
  view.save();
  const request = f.requests.expectOne('/api/v1/mosques/mosque-a');
  assert.equal(request.request.method, 'PATCH');
  assert.deepEqual(request.request.body, { version: 7, address: null });
  request.flush({ ...mosque, address: null, version: 8 });
  assert.equal(view.record()?.version, 8);
});
test('409 does not replace version or resubmit; explicit reload is required', async () => {
  const f = fixture();
  const view = await mosqueEditor(f);
  view.form.controls.name.setValue('اسم أحدث');
  view.save();
  f.requests
    .expectOne('/api/v1/mosques/mosque-a')
    .flush({}, { status: 409, statusText: 'Conflict' });
  view.save();
  assert.equal(view.record()?.version, 7);
  assert.equal(view.write.status().blocked, true);
  view.reload();
  f.requests.expectOne('/api/v1/mosques/mosque-a').flush({ ...mosque, version: 9 });
  assert.equal(view.write.status().blocked, false);
});
test('MosqueAdmin may edit an authorized mosque but cannot activate it or create one', async () => {
  const f = fixture('MosqueAdmin');
  const view = await mosqueEditor(f);
  view.setActive();
  f.requests.expectNone((r) => r.method === 'POST');
  view.form.controls.name.setValue('تعديل');
  view.save();
  f.requests.expectOne('/api/v1/mosques/mosque-a').flush({ ...mosque, name: 'تعديل', version: 8 });
});
test('MosqueAdmin cannot invoke mosque creation through the component', async () => {
  const f = fixture('MosqueAdmin', null);
  const view = f.make(() => new MosqueEditorComponent());
  await tick();
  view.form.controls.name.setValue('جامع');
  view.save();
  assert.equal(view.ready(), false);
});
test('mosque creation has explicit active state and navigates only after confirmed success', async () => {
  const f = fixture('SuperAdmin', null);
  const view = f.make(() => new MosqueEditorComponent());
  await tick();
  view.form.controls.name.setValue(' جامع جديد ');
  view.form.controls.isActive.setValue(false);
  view.save();
  const request = f.requests.expectOne('/api/v1/mosques');
  assert.deepEqual(request.request.body, {
    name: 'جامع جديد',
    description: null,
    address: null,
    phoneNumber: null,
    isActive: false,
  });
  assert.equal(f.navigations.length, 0);
  request.flush(mosque);
  assert.deepEqual(f.navigations, [['/mosques', 'mosque-a']]);
});
test('unknown creation result blocks another submission without repeating the request', async () => {
  const f = fixture('SuperAdmin', null);
  const view = f.make(() => new MosqueEditorComponent());
  await tick();
  view.form.controls.name.setValue('جامع');
  view.save();
  f.requests.expectOne('/api/v1/mosques').error(new Event('error') as ProgressEvent);
  view.save();
  assert.equal(view.write.status().blocked, true);
  assert.equal(f.navigations.length, 0);
});
test('mosque activation posts the original numeric version and rereads after 204', async () => {
  const f = fixture();
  const view = await mosqueEditor(f);
  view.setActive();
  const request = f.requests.expectOne('/api/v1/mosques/mosque-a/deactivate');
  assert.deepEqual(request.request.body, { version: 7 });
  request.flush(null);
  f.requests
    .expectOne('/api/v1/mosques/mosque-a')
    .flush({ ...mosque, isActive: false, version: 8 });
  assert.equal(view.record()?.isActive, false);
});
test('confirmed mosque edits update selected context without selecting another resource', async () => {
  const f = fixture();
  f.context.select(mosque, f.context.accountKey()!);
  const view = await mosqueEditor(f);
  view.form.controls.name.setValue('اسم محدث');
  view.save();
  f.requests
    .expectOne('/api/v1/mosques/mosque-a')
    .flush({ ...mosque, name: 'اسم محدث', version: 8 });
  assert.equal(f.context.selected()?.name, 'اسم محدث');
});
test('permission denial purges mosque form, record and selected context immediately', async () => {
  const f = fixture();
  f.context.select(mosque, f.context.accountKey()!);
  const view = await mosqueEditor(f);
  view.save();
  f.requests
    .expectOne('/api/v1/mosques/mosque-a')
    .flush({}, { status: 404, statusText: 'Not Found' });
  assert.equal(view.record(), null);
  assert.equal(view.ready(), false);
  assert.equal(f.context.selected(), null);
  assert.equal(view.form.controls.name.value, '');
});
test('late write success from a previous account cannot update context or navigate', async () => {
  const f = fixture();
  const view = await mosqueEditor(f);
  view.form.controls.name.setValue('اسم قديم');
  view.save();
  const old = f.requests.expectOne('/api/v1/mosques/mosque-a');
  f.switchAccount();
  assert.equal(view.record(), null);
  old.flush({ ...mosque, name: 'اسم قديم' });
  assert.equal(view.record(), null);
  assert.equal(f.navigations.length, 0);
  await tick();
  f.requests.expectOne('/api/v1/mosques/mosque-a').flush(mosque);
});
test('route changes cancel old reads and cannot show prior mosque data', async () => {
  const f = fixture();
  const view = f.make(() => new MosqueEditorComponent());
  await tick();
  const old = f.requests.expectOne('/api/v1/mosques/mosque-a');
  f.params.next(convertToParamMap({ id: 'mosque-b' }));
  await tick();
  assert.equal(old.cancelled, true);
  f.requests.expectOne('/api/v1/mosques/mosque-b').flush({ ...mosque, id: 'mosque-b' });
  assert.equal(view.record()?.id, 'mosque-b');
});

for (const version of ['stamp-a', null])
  test('admin patch preserves string/null version: ' + version, async () => {
    const f = fixture('SuperAdmin', 'manager-a');
    const view = await adminEditor(f, version);
    view.form.controls.phoneNumber.setValue('');
    view.save();
    const request = f.requests.expectOne('/api/v1/mosque-admins/manager-a');
    assert.deepEqual(request.request.body, { version, phoneNumber: null });
    request.flush({ ...manager, phoneNumber: null, version: 'next' });
    assert.equal(view.record()?.version, 'next');
  });
test('new admin preserves password spaces, clears the control and keeps role out of request', async () => {
  const f = fixture('SuperAdmin', null);
  const view = f.make(() => new MosqueAdminEditorComponent());
  await tick();
  view.form.setValue({
    userName: 'manager.new',
    phoneNumber: '',
    password: ' original password 7 with spaces ',
  });
  view.save();
  const request = f.requests.expectOne('/api/v1/mosque-admins');
  assert.deepEqual(request.request.body, {
    userName: 'manager.new',
    phoneNumber: null,
    password: ' original password 7 with spaces ',
  });
  assert.equal(view.form.controls.password.value, '');
  request.flush(manager);
});
for (const role of ['MosqueAdmin', 'Teacher', 'Guardian', 'Student'] as const)
  test('non-SuperAdmin cannot read or write manager accounts: ' + role, async () => {
    const f = fixture(role, 'manager-a');
    const view = f.make(() => new MosqueAdminEditorComponent());
    await tick();
    view.form.controls.userName.setValue('changed');
    view.save();
    view.resetPassword();
    view.setActive();
    assert.equal(view.record(), null);
  });
test('reset password uses newPassword and clears the secret before response', async () => {
  const f = fixture('SuperAdmin', 'manager-a');
  const view = await adminEditor(f);
  view.password.setValue(' original reset password 7 ');
  view.resetPassword();
  const request = f.requests.expectOne('/api/v1/users/manager-a/reset-password');
  assert.deepEqual(request.request.body, { newPassword: ' original reset password 7 ' });
  assert.equal(view.password.value, '');
  request.flush(null);
  f.requests.expectOne('/api/v1/mosque-admins/manager-a').flush({ ...manager, version: 'next' });
});
test('admin activation uses account endpoint without inventing a version parameter', async () => {
  const f = fixture('SuperAdmin', 'manager-a');
  const view = await adminEditor(f);
  view.setActive();
  const request = f.requests.expectOne('/api/v1/users/manager-a/deactivate');
  assert.deepEqual(request.request.body, {});
  request.flush(null);
  f.requests.expectOne('/api/v1/mosque-admins/manager-a').flush({ ...manager, isActive: false });
  assert.equal(view.record()?.isActive, false);
});
test('admin account conflicts preserve form edits and require rereading', async () => {
  const f = fixture('SuperAdmin', 'manager-a');
  const view = await adminEditor(f);
  view.form.controls.userName.setValue('edited');
  view.save();
  f.requests
    .expectOne('/api/v1/mosque-admins/manager-a')
    .flush({}, { status: 409, statusText: 'Conflict' });
  assert.equal(view.form.controls.userName.value, 'edited');
  view.save();
  assert.equal(view.record()?.version, 'stamp-a');
});
test('assignment ends the selected assignment ID, never the account ID', async () => {
  const f = fixture();
  const view = await assignments(f);
  view.end('assignment-old');
  const request = f.requests.expectOne('/api/v1/mosques/mosque-a/admins/assignment-old');
  assert.equal(request.request.method, 'DELETE');
  request.flush(null);
  f.requests.expectOne((r) => r.url === '/api/v1/mosques/mosque-a/admins').flush(paged([]));
});
test('assignment sends userId and refreshes from server after confirmation', async () => {
  const f = fixture();
  const view = await assignments(f);
  view.assign('manager-b');
  const request = f.requests.expectOne('/api/v1/mosques/mosque-a/admins');
  assert.deepEqual(request.request.body, { userId: 'manager-b' });
  request.flush({ id: 'assignment-new', userId: 'manager-b' });
  f.requests.expectOne((r) => r.url === '/api/v1/mosques/mosque-a/admins').flush(paged([]));
});
test('MosqueAdmin reads assignments without fetching global accounts and cannot assign or end', async () => {
  const f = fixture('MosqueAdmin');
  const view = await assignments(f);
  view.assign('manager-b');
  view.end('assignment-old');
  assert.equal(view.result()?.items[0]?.id, 'assignment-old');
});
test('write operation prevents double submissions and does not report success early', () => {
  const f = fixture();
  const key = signal('owner'),
    response = new Subject<void>();
  const write = f.make(() => new WriteOperation(key, () => true));
  let sent = 0,
    accepted = 0;
  const send = () => {
    sent++;
    return response;
  };
  write.run(send, () => accepted++);
  write.run(send, () => accepted++);
  assert.equal(sent, 1);
  assert.equal(write.status().notice, '');
  response.next();
  assert.equal(accepted, 1);
});
for (const status of [0, 200, 408, 500, 503])
  test(
    'uncertain mutation result blocks manual repeat until explicit reconciliation: ' + status,
    () => {
      const f = fixture();
      const response = new Subject<void>();
      const write = f.make(
        () =>
          new WriteOperation(
            () => 'owner',
            () => true,
          ),
      );
      let sent = 0;
      const send = () => {
        sent++;
        return response;
      };
      write.run(send, () => {});
      response.error(new HttpErrorResponse({ status }));
      write.run(send, () => {});
      assert.equal(sent, 1);
      assert.equal(write.status().blocked, true);
    },
  );
test('auth-required manual retry message does not become an unknown-commit message', () => {
  const f = fixture();
  const response = new Subject<void>();
  const write = f.make(
    () =>
      new WriteOperation(
        () => 'owner',
        () => true,
      ),
  );
  write.run(
    () => response,
    () => {},
  );
  response.error(new AuthRetryRequiredError());
  assert.equal(write.status().blocked, false);
  assert.match(write.status().failure!.message, /تجديد/);
});
test('synchronous transport failure releases busy state', () => {
  const f = fixture();
  const write = f.make(
    () =>
      new WriteOperation(
        () => 'owner',
        () => true,
      ),
  );
  write.run(
    () => {
      throw new Error('transport');
    },
    () => {},
  );
  assert.equal(write.status().busy, false);
  assert.equal(write.status().blocked, true);
});
test('rate limit cannot be bypassed by calling save again', () => {
  const f = fixture();
  const response = new Subject<void>();
  const write = f.make(
    () =>
      new WriteOperation(
        () => 'owner',
        () => true,
      ),
  );
  let sent = 0;
  const send = () => {
    sent++;
    return response;
  };
  write.run(send, () => {});
  response.error(new HttpErrorResponse({ status: 429 }));
  write.run(send, () => {});
  assert.equal(sent, 1);
  assert.equal(write.status().blocked, true);
});

test('confirmed write remains confirmed if the follow-up read fails', () => {
  const f = fixture();
  const response = new Subject<void>();
  const write = f.make(
    () =>
      new WriteOperation(
        () => 'owner',
        () => true,
      ),
  );
  write.run(
    () => response,
    () => {},
  );
  response.next();
  write.report(new HttpErrorResponse({ status: 503 }));
  assert.match(write.status().notice, /بنجاح/);
  assert.doesNotMatch(write.status().failure!.message, /نتيجة الحفظ/);
});
test('manager list sends false explicitly and cancels the previous page', async () => {
  const f = fixture();
  const directory = f.child.get(MosqueAdminDirectoryService);
  await tick();
  const old = f.requests.expectOne((r) => r.url === '/api/v1/mosque-admins');
  directory.filter({ isActive: false });
  assert.equal(old.cancelled, true);
  const request = f.requests.expectOne((r) => r.url === '/api/v1/mosque-admins');
  assert.equal(request.request.params.get('isActive'), 'false');
  assert.equal(request.request.params.get('pageSize'), '30');
  request.flush(paged([manager]));
});
test('manager search pending at an account change cannot run with the new identity', async () => {
  const f = fixture();
  const directory = f.child.get(MosqueAdminDirectoryService);
  await tick();
  f.requests.expectOne((r) => r.url === '/api/v1/mosque-admins').flush(paged([]));
  directory.search.setValue('previous-account');
  f.switchAccount();
  await tick();
  const request = f.requests.expectOne((r) => r.url === '/api/v1/mosque-admins');
  assert.equal(request.request.params.has('search'), false);
  request.flush(paged([]));
  await new Promise((r) => setTimeout(r, 350));
  assert.equal(directory.search.value, '');
});
test('manager search is cancelled and reconciled with the applied query after 429', async () => {
  const f = fixture();
  const directory = f.child.get(MosqueAdminDirectoryService);
  await tick();
  const request = f.requests.expectOne((r) => r.url === '/api/v1/mosque-admins');
  directory.search.setValue('unapplied');
  request.flush({}, { status: 429, statusText: 'Limited' });
  await tick();
  await new Promise((r) => setTimeout(r, 350));
  assert.equal(directory.search.value, directory.query().search);
  directory.reload();
});
test('logo-only changes skip PATCH and reject a stale version without an automatic retry', async () => {
  const f = fixture('SuperAdmin'),
    view = await mosqueEditor(f);
  view.imageChange.set(new File(['logo'], 'logo.png'));
  view.save();
  const upload = f.requests.expectOne('/api/v1/mosques/mosque-a/logo');
  assert.equal(upload.request.method, 'PUT');
  assert.equal(upload.request.headers.get('X-Record-Version'), '7');
  upload.flush({}, { status: 409, statusText: 'Conflict' });
  assert.equal(view.write.status().blocked, true);
  view.save();
  f.requests.expectNone((r) => r.method === 'PUT');
});
test('logo deletion sends only a scoped DELETE with version', async () => {
  const f = fixture('SuperAdmin'),
    view = await mosqueEditor(f);
  view.imageChange.set('remove');
  f.requests.expectNone((r) => r.method === 'DELETE');
  view.save();
  const request = f.requests.expectOne('/api/v1/mosques/mosque-a/logo');
  assert.equal(request.request.method, 'DELETE');
  assert.equal(request.request.headers.get('X-Record-Version'), '7');
  request.flush({ ...mosque, version: 8, hasLogo: false });
  assert.equal(view.record()?.version, 8);
  assert.equal(view.imageChange(), null);
});
