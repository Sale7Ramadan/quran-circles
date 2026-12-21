import '@angular/compiler';
import assert from 'node:assert/strict';
import { afterEach, test } from 'node:test';
import { DOCUMENT } from '@angular/common';
import {
  EnvironmentInjector,
  Injector,
  createEnvironmentInjector,
  runInInjectionContext,
  provideZonelessChangeDetection,
  ɵINJECTOR_SCOPE,
} from '@angular/core';
import {
  HttpClient,
  HttpHeaders,
  provideHttpClient,
  withInterceptors,
  withNoXsrfProtection,
} from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../src/app/core/auth/auth.service';
import { AuthSessionCoordinatorService } from '../src/app/core/auth/auth-session-coordinator.service';
import { authInterceptor } from '../src/app/core/auth/auth.interceptor';
import { administratorGuard, loginGuard } from '../src/app/core/auth/auth.guards';
import {
  AuthContextChangedError,
  AuthRetryRequiredError,
  AuthUser,
} from '../src/app/core/auth/auth.models';

const key = 'quran-circles.auth.v1';
const api = '/api/v1/auth/';
const tick = () => new Promise<void>((resolve) => setImmediate(resolve));
const tabs: { requests: HttpTestingController; injector: EnvironmentInjector }[] = [];

class BrowserGroup {
  data = new Map<string, string>();
  messages: unknown[] = [];
  channels = new Set<{ notify: () => void }>();
  queue = Promise.resolve();
  protocol = 'https:';
  denyStorage = false;
  denyWrites = false;
  denyChannel = false;
  storage = {
    getItem: (name: string) => {
      if (this.denyStorage) throw new Error('Storage unavailable');
      return this.data.get(name) ?? null;
    },
    setItem: (name: string, value: string) => {
      if (this.denyWrites) throw new Error('Storage unavailable');
      this.data.set(name, value);
    },
  };
  install() {
    const group = this;
    Object.defineProperty(globalThis, 'navigator', {
      configurable: true,
      value: {
        locks: {
          request: (_name: string, action: () => Promise<unknown>) => {
            const result = group.queue.then(action);
            group.queue = result.then(
              () => undefined,
              () => undefined,
            );
            return result;
          },
        },
      },
    });
    globalThis.BroadcastChannel = class {
      private listeners = new Set<() => void>();
      private peer = { notify: () => this.listeners.forEach((listener) => listener()) };
      constructor() {
        if (group.denyChannel) throw new Error('Channel unavailable');
        group.channels.add(this.peer);
      }
      addEventListener(_type: string, listener: () => void) {
        this.listeners.add(listener);
      }
      postMessage(message: unknown) {
        group.messages.push(message);
        for (const peer of group.channels) if (peer !== this.peer) queueMicrotask(peer.notify);
      }
      close() {
        group.channels.delete(this.peer);
      }
    } as unknown as typeof BroadcastChannel;
  }
  marker(phase: string, epoch = 'test-context') {
    this.data.set(key, JSON.stringify({ version: 1, epoch, phase }));
  }
}

function makeTab(group = new BrowserGroup()) {
  group.install();
  const events = new EventTarget();
  const documentEvents = new EventTarget();
  const location = {
    protocol: group.protocol,
    href: 'https://localhost:4200/preview',
    origin: 'https://localhost:4200',
  };
  const document = {
    cookie: '',
    location,
    addEventListener: documentEvents.addEventListener.bind(documentEvents),
    removeEventListener: documentEvents.removeEventListener.bind(documentEvents),
    defaultView: {
      location,
      localStorage: group.storage,
      document: documentEvents,
      addEventListener: events.addEventListener.bind(events),
      removeEventListener: events.removeEventListener.bind(events),
    },
  };
  const navigations: string[] = [];
  const injector = createEnvironmentInjector(
    [
      // Give the isolated injector Angular's application scope for HttpClient's root providers.
      { provide: ɵINJECTOR_SCOPE, useValue: 'root' },
      provideZonelessChangeDetection(),
      { provide: DOCUMENT, useValue: document },
      {
        provide: Router,
        useValue: {
          navigateByUrl: async (url: string) => {
            navigations.push(url);
            return true;
          },
          parseUrl: (url: string) => url,
        },
      },
      provideHttpClient(withNoXsrfProtection(), withInterceptors([authInterceptor])),
      provideHttpClientTesting(),
      AuthSessionCoordinatorService,
      AuthService,
    ],
    Injector.NULL as EnvironmentInjector,
  );
  const tab = {
    group,
    injector,
    events,
    navigations,
    auth: injector.get(AuthService),
    coordination: injector.get(AuthSessionCoordinatorService),
    http: injector.get(HttpClient),
    requests: injector.get(HttpTestingController),
  };
  tabs.push(tab);
  return tab;
}
type Tab = ReturnType<typeof makeTab>;
afterEach(() => {
  for (const tab of tabs.splice(0)) {
    tab.requests.verify();
    tab.injector.destroy();
  }
});

const user = (role: AuthUser['role'] = 'SuperAdmin'): AuthUser => ({
  userId: 'user-a',
  userName: 'admin',
  role,
  sessionId: 'session-a',
  scope: role === 'SuperAdmin' ? 'global' : 'self',
});
const token = (value = 'access-one', expiresAt = Date.now() + 900_000) => ({
  accessToken: value,
  expiresAt: new Date(expiresAt).toISOString(),
});
async function csrf(tab: Tab) {
  await tick();
  const request = tab.requests.expectOne(api + 'csrf-token');
  assert.equal(request.request.method, 'GET');
  assert.equal(request.request.headers.has('X-Client'), false);
  request.flush({ token: 'csrf-example' });
  await tick();
}
async function identity(tab: Tab, value = token(), account = user()) {
  await tick();
  const request = tab.requests.expectOne(api + 'me');
  assert.equal(request.request.headers.get('Authorization'), 'Bearer ' + value.accessToken);
  request.flush(account);
  await tick();
}
async function login(tab: Tab, account = user(), value = token()) {
  const operation = tab.auth.login(' admin ', ' example password with spaces ');
  await csrf(tab);
  const request = tab.requests.expectOne(api + 'login');
  assert.deepEqual(request.request.body, {
    userName: 'admin',
    password: ' example password with spaces ',
  });
  assert.equal(request.request.headers.get('X-CSRF-Token'), 'csrf-example');
  assert.equal(request.request.headers.has('X-Client'), false);
  assert.equal(request.request.withCredentials, true);
  request.flush(value);
  await identity(tab, value, account);
  await operation;
  return tab.auth.snapshot()!;
}
async function rotate(tab: Tab, value = token('access-two'), account = user()) {
  await csrf(tab);
  const request = tab.requests.expectOne(api + 'refresh');
  assert.deepEqual(request.request.body, {});
  assert.equal(request.request.headers.get('X-CSRF-Token'), 'csrf-example');
  assert.equal(request.request.headers.has('Authorization'), false);
  request.flush(value);
  await identity(tab, value, account);
}

test('browser login preserves password spaces and keeps credentials out of coordination', async () => {
  const tab = makeTab();
  const session = await login(tab);
  assert.equal(session.user.role, 'SuperAdmin');
  assert.equal(tab.auth.isAdministrator(), true);
  assert.equal(tab.auth.busy(), false);
  assert.equal(tab.auth.initializing(), false);
  const shared = JSON.stringify([...tab.group.data]) + JSON.stringify(tab.group.messages);
  for (const secret of [
    'access-one',
    'csrf-example',
    'example password',
    'session-a',
    'user-a',
    'admin',
    'SuperAdmin',
  ])
    assert(!shared.includes(secret));
});
for (const role of ['SuperAdmin', 'MosqueAdmin', 'Teacher', 'Guardian', 'Student'] as const) {
  test('guard follows live me role: ' + role, async () => {
    const tab = makeTab();
    await login(tab, user(role));
    const allowed = ['SuperAdmin', 'MosqueAdmin'].includes(role);
    assert.equal(
      await runInInjectionContext(tab.injector, () => administratorGuard({}, [])),
      allowed ? true : '/forbidden',
    );
    assert.equal(
      await runInInjectionContext(tab.injector, () => loginGuard({} as never, {} as never)),
      allowed ? '/mosques' : '/forbidden',
    );
  });
}
test('initialization is single-flight and restores using CSRF, refresh and me', async () => {
  const tab = makeTab();
  const one = tab.auth.initialize(),
    two = tab.auth.initialize();
  assert.equal(one, two);
  await rotate(tab, token());
  await Promise.all([one, two]);
  assert.equal(tab.auth.user()?.userName, 'admin');
  assert.equal(tab.auth.initializing(), false);
});
test('anonymous 401 settles initialization without repeated refresh', async () => {
  const tab = makeTab();
  const operation = tab.auth.initialize();
  await csrf(tab);
  tab.requests.expectOne(api + 'refresh').flush({}, { status: 401, statusText: 'Unauthorized' });
  await operation;
  assert.equal(tab.auth.user(), null);
  assert.equal(tab.auth.initializing(), false);
  assert.equal(tab.auth.notice(), '');
  await tab.auth.initialize();
  tab.requests.expectNone(api + 'refresh');
});
test('invalid login returns a generic message and releases busy state', async () => {
  const tab = makeTab();
  const operation = tab.auth.login('admin', 'invalid'),
    rejected = assert.rejects(operation);
  await csrf(tab);
  tab.requests.expectOne(api + 'login').flush({}, { status: 401, statusText: 'Unauthorized' });
  await rejected;
  assert.equal(tab.auth.user(), null);
  assert.match(tab.auth.notice(), /اسم المستخدم أو كلمة المرور/);
  assert.equal(tab.auth.busy(), false);
});
test('malformed expiry never publishes the account', async () => {
  const tab = makeTab();
  const operation = tab.auth.login('admin', 'invalid'),
    rejected = assert.rejects(operation);
  await csrf(tab);
  tab.requests.expectOne(api + 'login').flush({ accessToken: 'token', expiresAt: 'bad-date' });
  await rejected;
  tab.requests.expectNone(api + 'me');
  assert.equal(tab.auth.snapshot(), null);
});
test('unknown role fails closed', async () => {
  const tab = makeTab();
  const operation = tab.auth.login('admin', 'invalid'),
    rejected = assert.rejects(operation);
  await csrf(tab);
  tab.requests.expectOne(api + 'login').flush(token());
  await tick();
  tab.requests.expectOne(api + 'me').flush({ ...user(), role: 'UnrecognizedRole' });
  await rejected;
  assert.equal(tab.auth.user(), null);
});
test('two refresh callers in one tab share one rotation', async () => {
  const tab = makeTab(),
    session = await login(tab);
  const one = tab.auth.refresh(session),
    two = tab.auth.refresh(session);
  assert.equal(one, two);
  await rotate(tab);
  const values = await Promise.all([one, two]);
  assert.equal(values[0].token, 'access-two');
  assert.equal(values[0], values[1]);
});
test('separate tabs serialize cookie rotations without sharing tokens', async () => {
  const group = new BrowserGroup(),
    a = makeTab(group),
    b = makeTab(group);
  const first = a.auth.initialize(),
    second = b.auth.initialize();
  await csrf(a);
  b.requests.expectNone(api + 'csrf-token');
  a.requests.expectOne(api + 'refresh').flush(token());
  await identity(a);
  await first;
  await rotate(b, token('access-b'));
  await second;
  assert.equal(a.auth.snapshot()?.token, 'access-one');
  assert.equal(b.auth.snapshot()?.token, 'access-b');
});
test('pending rotation left by a closed tab prevents automatic reuse', async () => {
  const group = new BrowserGroup();
  group.marker('pending');
  const tab = makeTab(group);
  await tab.auth.initialize();
  tab.requests.expectNone(api + 'refresh');
  assert.equal(JSON.parse(group.data.get(key)!).phase, 'blocked');
});
test('unknown refresh result blocks restoration in a new tab', async () => {
  const group = new BrowserGroup(),
    a = makeTab(group),
    session = await login(a);
  const operation = a.auth.refresh(session),
    rejected = assert.rejects(operation);
  await csrf(a);
  a.requests.expectOne(api + 'refresh').error({ type: 'error' } as ProgressEvent);
  await rejected;
  const b = makeTab(group);
  await b.auth.initialize();
  b.requests.expectNone(api + 'refresh');
  assert.equal(a.auth.snapshot(), null);
  assert.equal(b.auth.user(), null);
});
test('CSRF failure before rotation preserves the account and allows a later attempt', async () => {
  const tab = makeTab(),
    session = await login(tab);
  const operation = tab.auth.refresh(session),
    rejected = assert.rejects(operation);
  await tick();
  tab.requests.expectOne(api + 'csrf-token').error({ type: 'error' } as ProgressEvent);
  await rejected;
  assert.equal(tab.auth.user()?.userId, 'user-a');
  const second = tab.auth.refresh(session);
  await rotate(tab);
  await second;
});
for (const value of ['4', new Date(Date.now() + 30_000).toUTCString()]) {
  test('429 respects Retry-After: ' + value, async () => {
    const tab = makeTab();
    const operation = tab.auth.login('admin', 'invalid'),
      rejected = assert.rejects(operation);
    await csrf(tab);
    tab.requests.expectOne(api + 'login').flush(
      {},
      {
        status: 429,
        statusText: 'Too Many Requests',
        headers: new HttpHeaders({ 'Retry-After': value }),
      },
    );
    await rejected;
    await assert.rejects(tab.auth.login('admin', 'invalid'));
    tab.requests.expectNone(api + 'csrf-token');
    assert.match(tab.auth.notice(), /انتظر/);
  });
}
test('logout clears local state first and confirms with CSRF and Bearer', async () => {
  const tab = makeTab();
  await login(tab);
  const operation = tab.auth.logout();
  assert.equal(tab.auth.user(), null);
  assert.equal(JSON.parse(tab.group.data.get(key)!).phase, 'blocked');
  await csrf(tab);
  const request = tab.requests.expectOne(api + 'logout');
  assert.equal(request.request.headers.get('Authorization'), 'Bearer access-one');
  request.flush(null);
  await operation;
  assert.match(tab.auth.notice(), /تم تسجيل الخروج/);
  assert.equal(tab.navigations.at(-1), '/login');
});
test('offline logout stays blocked after opening a new tab', async () => {
  const group = new BrowserGroup(),
    tab = makeTab(group);
  await login(tab);
  const operation = tab.auth.logout();
  await csrf(tab);
  tab.requests.expectOne(api + 'logout').error({ type: 'error' } as ProgressEvent);
  await operation;
  const other = makeTab(group);
  await other.auth.initialize();
  assert.equal(other.auth.user(), null);
  other.requests.expectNone(api + 'refresh');
  assert.match(tab.auth.notice(), /لم يتأكد/);
});
test('logout clears an authenticated peer', async () => {
  const group = new BrowserGroup(),
    a = makeTab(group),
    b = makeTab(group);
  await login(a);
  const restoration = b.auth.initialize();
  await rotate(b, token('access-b'));
  await restoration;
  const operation = a.auth.logout();
  await csrf(a);
  a.requests.expectOne(api + 'logout').flush(null);
  await operation;
  await tick();
  assert.equal(b.auth.user(), null);
});
for (const phase of ['blocked', 'pending']) {
  test('account change discards late refresh: ' + phase, async () => {
    const tab = makeTab(),
      session = await login(tab);
    const operation = tab.auth.refresh(session),
      rejected = assert.rejects(operation, AuthContextChangedError);
    await csrf(tab);
    tab.group.marker(phase, 'new-context');
    tab.requests.expectOne(api + 'refresh').flush(token('late-token'));
    await rejected;
    tab.requests.expectNone(api + 'me');
    assert.equal(tab.auth.snapshot(), null);
  });
}
for (const endpoint of [
  'https://external.example/api/v1/mosques',
  '/api/v10/mosques',
  '/assets/example.json',
]) {
  test('no Bearer outside the trusted API: ' + endpoint, async () => {
    const tab = makeTab();
    await login(tab);
    const operation = firstValueFrom(tab.http.get(endpoint));
    const request = tab.requests.expectOne(endpoint);
    assert.equal(request.request.headers.has('Authorization'), false);
    request.flush({});
    await operation;
  });
}
test('a GET 401 rotates and retries exactly once', async () => {
  const tab = makeTab();
  await login(tab);
  const operation = firstValueFrom(tab.http.get('/api/v1/mosques'));
  await tick();
  const original = tab.requests.expectOne('/api/v1/mosques');
  assert.equal(original.request.headers.get('Authorization'), 'Bearer access-one');
  original.flush({}, { status: 401, statusText: 'Unauthorized' });
  await rotate(tab);
  const retry = tab.requests.expectOne('/api/v1/mosques');
  assert.equal(retry.request.headers.get('Authorization'), 'Bearer access-two');
  retry.flush({ ok: true });
  assert.deepEqual(await operation, { ok: true });
});
test('a second 401 cannot loop and clears the session', async () => {
  const tab = makeTab();
  await login(tab);
  const operation = firstValueFrom(tab.http.get('/api/v1/mosques')),
    rejected = assert.rejects(operation);
  await tick();
  tab.requests.expectOne('/api/v1/mosques').flush({}, { status: 401, statusText: 'Unauthorized' });
  await rotate(tab);
  tab.requests.expectOne('/api/v1/mosques').flush({}, { status: 401, statusText: 'Unauthorized' });
  await rejected;
  tab.requests.expectNone(api + 'refresh');
  assert.equal(tab.auth.snapshot(), null);
});
for (const status of [403, 404, 409, 429, 500]) {
  test('status ' + status + ' does not trigger refresh', async () => {
    const tab = makeTab();
    await login(tab);
    const operation = firstValueFrom(tab.http.get('/api/v1/mosques')),
      rejected = assert.rejects(operation);
    await tick();
    tab.requests.expectOne('/api/v1/mosques').flush({}, { status, statusText: 'Rejected' });
    await rejected;
    tab.requests.expectNone(api + 'refresh');
    assert.equal(tab.auth.user()?.userId, 'user-a');
  });
}
test('writes are not replayed after 401', async () => {
  const tab = makeTab();
  await login(tab);
  const operation = firstValueFrom(tab.http.post('/api/v1/mosques', { name: 'example' }));
  const rejected = assert.rejects(operation, AuthRetryRequiredError);
  await tick();
  tab.requests.expectOne('/api/v1/mosques').flush({}, { status: 401, statusText: 'Unauthorized' });
  await rotate(tab);
  await rejected;
  tab.requests.expectNone('/api/v1/mosques');
});
test('an uncertain write is not retried and does not log out', async () => {
  const tab = makeTab();
  await login(tab);
  const operation = firstValueFrom(tab.http.post('/api/v1/mosques', {})),
    rejected = assert.rejects(operation);
  await tick();
  tab.requests.expectOne('/api/v1/mosques').error({ type: 'error' } as ProgressEvent);
  await rejected;
  tab.requests.expectNone(api + 'refresh');
  assert.equal(tab.auth.user()?.userId, 'user-a');
});
test('late response from an old account is never emitted', async () => {
  const tab = makeTab();
  await login(tab);
  const operation = firstValueFrom(tab.http.get('/api/v1/mosques'));
  const rejected = assert.rejects(operation, AuthContextChangedError);
  await tick();
  tab.group.marker('active', 'another-account');
  tab.requests.expectOne('/api/v1/mosques').flush({ private: 'old-account-data' });
  await rejected;
});
test('corrupt marker blocks restoration but explicit login can recover', async () => {
  const group = new BrowserGroup();
  group.data.set(key, '{invalid json');
  const tab = makeTab(group);
  await tab.auth.initialize();
  tab.requests.expectNone(api + 'refresh');
  await login(tab);
  assert.equal(tab.auth.isAdministrator(), true);
});
test('HTTP cannot initiate authentication calls', async () => {
  const group = new BrowserGroup();
  group.protocol = 'http:';
  const tab = makeTab(group);
  assert.equal(tab.auth.supported, false);
  await tab.auth.initialize();
  tab.requests.expectNone(api + 'csrf-token');
});
test('restricted BroadcastChannel fails closed without crashing', async () => {
  const group = new BrowserGroup();
  group.denyChannel = true;
  const tab = makeTab(group);
  assert.equal(tab.auth.supported, false);
  await tab.auth.initialize();
  assert.equal(tab.auth.user(), null);
});
test('corrupt storage cannot prevent local logout', async () => {
  const tab = makeTab();
  await login(tab);
  tab.group.data.set(key, 'bad');
  await tab.auth.logout();
  assert.equal(tab.auth.user(), null);
  assert.equal(JSON.parse(tab.group.data.get(key)!).phase, 'blocked');
});

test('a late 401 reuses an already renewed access token', async () => {
  const tab = makeTab(),
    original = await login(tab);
  const renewal = tab.auth.refresh(original);
  await rotate(tab);
  await renewal;
  assert.equal((await tab.auth.refresh(original)).token, 'access-two');
  tab.requests.expectNone(api + 'csrf-token');
});

test('near-expiry requests refresh before sending their first API request', async (context) => {
  const tab = makeTab();
  await login(tab);
  const now = Date.now();
  context.mock.method(Date, 'now', () => now + 901_000);
  const operation = firstValueFrom(tab.http.get('/api/v1/mosques'));
  await tick();
  tab.requests.expectNone('/api/v1/mosques');
  await rotate(tab);
  const request = tab.requests.expectOne('/api/v1/mosques');
  assert.equal(request.request.headers.get('Authorization'), 'Bearer access-two');
  request.flush({});
  await operation;
});

test('expired access can confirm logout by renewing under the same lock', async (context) => {
  const tab = makeTab();
  await login(tab);
  const now = Date.now();
  context.mock.method(Date, 'now', () => now + 901_000);
  const operation = tab.auth.logout();
  await csrf(tab);
  const renewed = token('logout-access');
  tab.requests.expectOne(api + 'refresh').flush(renewed);
  await identity(tab, renewed);
  const request = tab.requests.expectOne(api + 'logout');
  assert.equal(request.request.headers.get('Authorization'), 'Bearer logout-access');
  request.flush(null);
  await operation;
  assert.match(tab.auth.notice(), /تم تسجيل الخروج/);
});

test('unknown refresh clears memory even if writing the blocked marker fails', async () => {
  const tab = makeTab(),
    session = await login(tab);
  const operation = tab.auth.refresh(session),
    rejected = assert.rejects(operation);
  await csrf(tab);
  tab.group.denyWrites = true;
  tab.requests.expectOne(api + 'refresh').error({ type: 'error' } as ProgressEvent);
  await rejected;
  assert.equal(tab.auth.user(), null);
  tab.group.denyWrites = false;
  const other = makeTab(tab.group);
  await other.auth.initialize();
  other.requests.expectNone(api + 'refresh');
});

test('parallel 401 reads share one refresh in their tab', async () => {
  const tab = makeTab();
  await login(tab);
  const one = firstValueFrom(tab.http.get('/api/v1/mosques/a'));
  const two = firstValueFrom(tab.http.get('/api/v1/mosques/b'));
  await tick();
  tab.requests
    .expectOne('/api/v1/mosques/a')
    .flush({}, { status: 401, statusText: 'Unauthorized' });
  tab.requests
    .expectOne('/api/v1/mosques/b')
    .flush({}, { status: 401, statusText: 'Unauthorized' });
  await rotate(tab);
  tab.requests.expectOne('/api/v1/mosques/a').flush({ id: 'a' });
  tab.requests.expectOne('/api/v1/mosques/b').flush({ id: 'b' });
  assert.deepEqual(await Promise.all([one, two]), [{ id: 'a' }, { id: 'b' }]);
});

test('a context change before the first send prevents a stale write', async () => {
  const tab = makeTab();
  await login(tab);
  const operation = firstValueFrom(tab.http.post('/api/v1/mosques', { name: 'example' }));
  const rejected = assert.rejects(operation, AuthContextChangedError);
  tab.group.marker('active', 'new-context');
  await rejected;
  tab.requests.expectNone('/api/v1/mosques');
});
