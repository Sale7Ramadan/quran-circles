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
import { FormControl } from '@angular/forms';
import {
  HttpErrorResponse,
  HttpHeaders,
  provideHttpClient,
  withNoXsrfProtection,
} from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AuthService } from '../src/app/core/auth/auth.service';
import {
  AccessSession,
  AuthContextChangedError,
  AuthRetryRequiredError,
  AuthUser,
} from '../src/app/core/auth/auth.models';
import { MosqueContextService } from '../src/app/core/mosque-context.service';
import { apiFailure } from '../src/app/core/http/api-error';
import { MosquesApiService } from '../src/app/features/mosques/mosques.api';
import { MosqueDirectoryService } from '../src/app/features/mosques/mosque-directory.service';
import { MosqueDetails, MosqueSummary } from '../src/app/features/mosques/mosques.models';
import { MosqueListComponent } from '../src/app/features/mosques/mosque-list/mosque-list.component';

async function tick() {
  // Drive Angular's public application cycle; wall-clock scheduling is not a test assertion.
  for (const f of fixtures) f.root.get(ApplicationRef).tick();
  await new Promise<void>((resolve) => setImmediate(resolve));
  for (const f of fixtures) f.root.get(ApplicationRef).tick();
}
const fixtures: {
  root: EnvironmentInjector;
  child: EnvironmentInjector;
  requests: HttpTestingController;
}[] = [];
const mosque = (id = 'mosque-a', isActive = true): MosqueDetails => ({
  id,
  name: `جامع ${id}`,
  address: 'عنوان تجريبي',
  phoneNumber: null,
  isActive,
  createdAt: '2026-12-01T00:00:00Z',
  version: 7,
  description: null,
  updatedAt: null,
});
function page(items: MosqueSummary[], totalCount = items.length, number = 1, size = 30) {
  const totalPages = Math.ceil(totalCount / size);
  return {
    items,
    page: number,
    pageSize: size,
    totalCount,
    totalPages,
    hasNextPage: number < totalPages,
    hasPreviousPage: number > 1,
  };
}

function fixture(role: AuthUser['role'] = 'SuperAdmin') {
  const account = signal<AuthUser | null>({
    userId: 'user-a',
    userName: 'admin',
    sessionId: 'session-a',
    role,
    scope: 'global',
  });
  let epoch = 'epoch-a';
  const auth = {
    user: account.asReadonly(),
    isAdministrator: computed(() => ['SuperAdmin', 'MosqueAdmin'].includes(account()?.role ?? '')),
    snapshot: (): AccessSession | null => {
      const user = account();
      return user ? { token: 'test-access', expiresAt: Date.now() + 900_000, epoch, user } : null;
    },
  };
  const root = createEnvironmentInjector(
    [
      { provide: ɵINJECTOR_SCOPE, useValue: 'root' },
      provideZonelessChangeDetection(),
      provideHttpClient(withNoXsrfProtection()),
      provideHttpClientTesting(),
      { provide: AuthService, useValue: auth },
      MosqueContextService,
      MosquesApiService,
    ],
    Injector.NULL as EnvironmentInjector,
  );
  const child = createEnvironmentInjector([MosqueDirectoryService], root);
  const result = {
    root,
    child,
    account,
    auth,
    directory: child.get(MosqueDirectoryService),
    context: root.get(MosqueContextService),
    requests: root.get(HttpTestingController),
    switchAccount(id: string | null) {
      epoch = `epoch-${id}`;
      account.set(
        id ? { userId: id, userName: id, sessionId: `session-${id}`, role, scope: 'global' } : null,
      );
    },
  };
  fixtures.push(result);
  return result;
}
type Fixture = ReturnType<typeof fixture>;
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
async function list(f: Fixture) {
  await tick();
  return f.requests.expectOne((request) => request.url === '/api/v1/mosques');
}
async function multiple(f: Fixture) {
  (await list(f)).flush(page([mosque(), mosque('mosque-b')]));
}
function choose(f: Fixture, id = 'mosque-a') {
  f.directory.choose(id);
  return f.requests.expectOne('/api/v1/mosques/' + id);
}

test('first list follows server paging contract without loading all mosques', async () => {
  const f = fixture();
  const request = await list(f);
  assert.equal(request.request.method, 'GET');
  assert.deepEqual(request.request.params.keys().sort(), [
    'page',
    'pageSize',
    'sortBy',
    'sortDirection',
  ]);
  assert.equal(request.request.params.get('pageSize'), '30');
  assert.equal(request.request.params.get('sortBy'), 'createdAt');
  assert.equal(request.request.params.get('sortDirection'), 'desc');
  assert.equal(f.directory.page().result, null);
  request.flush(page([mosque(), mosque('mosque-b')], 300));
  assert.equal(f.directory.page().result?.totalCount, 300);
  assert.equal(f.context.selected(), null);
});

for (const active of [true, false])
  test(`only unfiltered mosque is verified then selected: active=${active}`, async () => {
    const f = fixture();
    (await list(f)).flush(page([mosque('only', active)]));
    assert.equal(f.context.selected(), null);
    const detail = f.requests.expectOne('/api/v1/mosques/only');
    detail.flush(mosque('only', active));
    assert.deepEqual(f.context.selected(), { id: 'only', name: 'جامع only', isActive: active });
    assert.equal(Object.hasOwn(f.context.selected()!, 'phoneNumber'), false);
  });

test('zero available mosques is a ready empty state, without selection requests', async () => {
  const f = fixture();
  (await list(f)).flush(page([]));
  assert.equal(f.directory.page().status, 'ready');
  assert.equal(f.context.selected(), null);
});

test('single search match is not auto-selected', async () => {
  const f = fixture();
  await multiple(f);
  f.directory.filter({ search: ' جامع ' });
  const request = await list(f);
  assert.equal(request.request.params.get('search'), 'جامع');
  request.flush(page([mosque()]));
  assert.equal(f.context.selected(), null);
});

test('single status-filtered result is not auto-selected and false is sent explicitly', async () => {
  const f = fixture();
  await multiple(f);
  f.directory.filter({ isActive: false });
  const request = await list(f);
  assert.equal(request.request.params.get('isActive'), 'false');
  request.flush(page([mosque('inactive', false)]));
  assert.equal(f.context.selected(), null);
});

test('filter and sort reset page to one and retain page size', async () => {
  const f = fixture();
  await multiple(f);
  f.directory.paginate(2, 50);
  (await list(f)).flush(page([mosque(), mosque('mosque-b')], 100, 2, 50));
  f.directory.filter({ search: 'جامع', sortBy: 'name', sortDirection: 'asc' });
  const request = await list(f);
  assert.equal(request.request.params.get('page'), '1');
  assert.equal(request.request.params.get('pageSize'), '50');
  assert.equal(request.request.params.get('sortBy'), 'name');
  request.flush(page([], 0, 1, 50));
});

test('new list request cancels the preceding search and hides old rows', async () => {
  const f = fixture();
  await multiple(f);
  f.directory.filter({ search: 'أول' });
  const old = await list(f);
  f.directory.filter({ search: 'ثان' });
  assert.equal(old.cancelled, true);
  assert.equal(f.directory.page().result, null);
  (await list(f)).flush(page([mosque('latest')], 1));
  assert.equal(f.directory.page().result?.items[0]?.id, 'latest');
});

test('page sizes outside 1..100 and invalid pages cannot issue requests', async () => {
  const f = fixture();
  await multiple(f);
  for (const [number, size] of [
    [0, 30],
    [1, 101],
    [1, 0],
    [1.5, 30],
    [1, 30.5],
  ])
    f.directory.paginate(number!, size!);
  assert.equal(f.directory.query().page, 1);
  f.requests.expectNone((request) => request.url.startsWith('/api/'));
});

test('empty out-of-range page moves back to the current last page once', async () => {
  const f = fixture();
  await multiple(f);
  f.directory.paginate(3, 30);
  (await list(f)).flush(page([], 31, 3));
  const last = await list(f);
  assert.equal(last.request.params.get('page'), '2');
  last.flush(page([mosque()], 31, 2));
  assert.equal(f.directory.query().page, 2);
});

test('selection always fetches current details and cancels the preceding choice', async () => {
  const f = fixture();
  await multiple(f);
  const old = choose(f);
  const latest = choose(f, 'mosque-b');
  assert.equal(old.cancelled, true);
  assert.equal(f.context.selected(), null);
  latest.flush(mosque('mosque-b'));
  assert.equal(f.context.selected()?.id, 'mosque-b');
});

for (const status of [403, 404, 409])
  test(`rejected selection remains empty without automatic retry: ${status}`, async () => {
    const f = fixture();
    await multiple(f);
    choose(f).flush(
      { detail: 'never show this response detail' },
      { status, statusText: 'Rejected' },
    );
    assert.equal(f.context.selected(), null);
    assert.equal(f.directory.selection().error?.status, status);
    assert.equal(f.directory.selection().error?.message.includes('never show'), false);
  });

test('network failure clears pending selection without ending the account', async () => {
  const f = fixture();
  await multiple(f);
  choose(f).error(new Event('error') as ProgressEvent);
  assert.equal(f.directory.selection().pendingId, null);
  assert.ok(f.auth.user());
  assert.equal(f.directory.selection().error?.status, 0);
});

test('failed automatic selection is not retried by later list refreshes', async () => {
  const f = fixture();
  (await list(f)).flush(page([mosque()]));
  f.requests
    .expectOne('/api/v1/mosques/mosque-a')
    .flush({}, { status: 404, statusText: 'Not Found' });
  f.directory.reload();
  (await list(f)).flush(page([mosque()]));
  assert.equal(f.context.selected(), null);
});

test('reload revalidates the chosen mosque and revoked access clears it', async () => {
  const f = fixture();
  await multiple(f);
  choose(f).flush(mosque());
  f.directory.reload();
  assert.equal(f.context.selected(), null);
  (await list(f)).flush(page([mosque('mosque-b'), mosque('mosque-c')]));
  f.requests
    .expectOne('/api/v1/mosques/mosque-a')
    .flush({}, { status: 404, statusText: 'Not Found' });
  assert.equal(f.context.selected(), null);
});

test('list scope rejection cancels an in-flight choice and clears rows', async () => {
  const f = fixture();
  await multiple(f);
  const detail = choose(f);
  f.directory.reload();
  (await list(f)).flush({}, { status: 403, statusText: 'Forbidden' });
  assert.equal(detail.cancelled, true);
  assert.equal(f.context.selected(), null);
  assert.equal(f.directory.page().result, null);
  assert.equal(f.directory.page().status, 'error');
});

test('empty unfiltered scope cancels an in-flight choice', async () => {
  const f = fixture();
  await multiple(f);
  const detail = choose(f);
  f.directory.reload();
  (await list(f)).flush(page([]));
  assert.equal(detail.cancelled, true);
  assert.equal(f.context.selected(), null);
});

test('account changes synchronously conceal selection and rows before effects run', async () => {
  const f = fixture();
  await multiple(f);
  choose(f).flush(mosque());
  f.switchAccount('other');
  assert.equal(f.context.selected(), null);
  assert.equal(f.directory.page().result, null);
  const request = await list(f);
  request.flush(page([]));
  assert.equal(f.directory.query().search, '');
});

test('account switch cancels pending list and details without reusing the prior selection', async () => {
  const f = fixture();
  await multiple(f);
  const detail = choose(f);
  f.directory.filter({ search: 'old account' });
  const oldList = await list(f);
  f.switchAccount('other');
  const next = await list(f);
  assert.equal(detail.cancelled, true);
  assert.equal(oldList.cancelled, true);
  assert.equal(next.request.params.has('search'), false);
  next.flush(page([]));
});

test('logout clears context, cancels pending reads and starts no anonymous requests', async () => {
  const f = fixture();
  const request = await list(f);
  f.switchAccount(null);
  await tick();
  assert.equal(request.cancelled, true);
  assert.equal(f.context.selected(), null);
});

test('same-session token renewal preserves the chosen mosque', async () => {
  const f = fixture();
  await multiple(f);
  choose(f).flush(mosque());
  f.account.set({ ...f.account()! });
  await tick();
  assert.equal(f.context.selected()?.id, 'mosque-a');
});

test('old-account selection cannot be applied to the new account', async () => {
  const f = fixture();
  await multiple(f);
  const owner = f.context.accountKey()!;
  f.switchAccount('other');
  assert.throws(() => f.context.select(mosque(), owner), AuthContextChangedError);
  (await list(f)).flush(page([]));
});

for (const role of ['Teacher', 'Guardian', 'Student'] as const)
  test(`directory starts no request for non-admin ${role}`, async () => {
    const f = fixture(role);
    await tick();
    assert.equal(f.context.accountKey(), null);
    f.directory.reload();
    f.directory.choose('mosque-a');
  });

test('MosqueAdmin consumes the server-scoped list without a client-supplied user ID', async () => {
  const f = fixture('MosqueAdmin');
  const request = await list(f);
  assert.equal(request.request.params.has('userId'), false);
  request.flush(page([]));
});

test('leaving the page cancels its reads while retaining confirmed shared selection', async () => {
  const f = fixture();
  await multiple(f);
  choose(f).flush(mosque());
  f.directory.filter({ search: 'pending' });
  const request = await list(f);
  f.child.destroy();
  assert.equal(request.cancelled, true);
  assert.equal(f.context.selected()?.id, 'mosque-a');
});

test('429 blocks page, filter and selection actions until Retry-After expires', async () => {
  const original = Date.now;
  let now = 1_800_000_000_000;
  Date.now = () => now;
  try {
    const f = fixture();
    (await list(f)).flush(
      {},
      { status: 429, statusText: 'Too Many Requests', headers: { 'Retry-After': '4' } },
    );
    assert.equal(f.directory.retrySeconds(), 4);
    f.directory.reload();
    f.directory.filter({ search: 'blocked' });
    f.directory.paginate(2, 30);
    f.directory.choose('blocked');
    f.requests.expectNone((request) => request.url.startsWith('/api/'));
    now += 4_001;
    f.directory.reload();
    (await list(f)).flush(page([]));
    assert.equal(f.directory.retrySeconds(), 0);
  } finally {
    Date.now = original;
  }
});

for (const status of [400, 401, 403, 404, 409, 429, 500])
  test(`safe general HTTP error ${status} never echoes raw server details`, () => {
    const failure = apiFailure(
      new HttpErrorResponse({
        status,
        error: { title: 'secret title', detail: '<script>secret</script>' },
      }),
      1_000,
    );
    assert.equal(failure.status, status);
    assert.equal(failure.message.includes('secret'), false);
  });

test('validation errors are extracted separately without trusting raw detail', () => {
  const failure = apiFailure(
    new HttpErrorResponse({
      status: 400,
      error: { errors: { search: ['قيمة غير صالحة', 42], page: 'bad shape' }, detail: 'hidden' },
    }),
  );
  assert.deepEqual(failure.fieldErrors, { search: ['قيمة غير صالحة'] });
});

test('Retry-After supports seconds, dates and a conservative malformed fallback', () => {
  const now = 1_800_000_000_000;
  for (const [header, expected] of [
    ['5', 5_000],
    [new Date(now + 8_000).toUTCString(), 8_000],
    ['bad', 30_000],
  ] as const) {
    const failure = apiFailure(
      new HttpErrorResponse({ status: 429, headers: new HttpHeaders({ 'Retry-After': header }) }),
      now,
    );
    assert.equal(failure.retryAt, now + expected);
  }
});

test('known auth flow errors keep their user-safe action message', () => {
  const error = new AuthRetryRequiredError();
  assert.equal(apiFailure(error).message, error.message);
});

test('the actual search control waits 300ms and emits only the latest text', async () => {
  const f = fixture();
  const component = runInInjectionContext(f.child, () => new MosqueListComponent());
  const search = (component as unknown as { search: FormControl<string> }).search;
  await multiple(f);
  search.setValue('أول');
  search.setValue('آخر');
  f.requests.expectNone((request) => request.url === '/api/v1/mosques');
  await new Promise((resolve) => setTimeout(resolve, 350));
  const request = await list(f);
  assert.equal(request.request.params.get('search'), 'آخر');
  request.flush(page([]));
  f.switchAccount('other');
  (await list(f)).flush(page([]));
  assert.equal(search.value, '');
});

test('destroying the search control subscription cancels its pending debounce', async () => {
  const f = fixture();
  const component = runInInjectionContext(f.child, () => new MosqueListComponent());
  await multiple(f);
  (component as unknown as { search: FormControl<string> }).search.setValue('لن يرسل');
  f.child.destroy();
  await new Promise((resolve) => setTimeout(resolve, 350));
  f.requests.expectNone((request) => request.url.startsWith('/api/'));
});

test('a pending search from the prior account never runs under the new account', async () => {
  const f = fixture();
  const component = runInInjectionContext(f.child, () => new MosqueListComponent());
  const search = (component as unknown as { search: FormControl<string> }).search;
  await multiple(f);
  search.setValue('اسم من الحساب القديم');
  f.switchAccount('other');
  const request = await list(f);
  assert.equal(request.request.params.has('search'), false);
  request.flush(page([]));
  await new Promise((resolve) => setTimeout(resolve, 350));
  assert.equal(search.value, '');
  f.requests.expectNone((request) => request.url.startsWith('/api/'));
});

test('rate limiting cancels queued search text and restores the applied query', async () => {
  const f = fixture();
  const component = runInInjectionContext(f.child, () => new MosqueListComponent());
  const search = (component as unknown as { search: FormControl<string> }).search;
  await multiple(f);
  search.setValue('لم ينفذ');
  choose(f).flush(
    {},
    { status: 429, statusText: 'Too Many Requests', headers: { 'Retry-After': '2' } },
  );
  await tick();
  await new Promise((resolve) => setTimeout(resolve, 350));
  assert.equal(search.value, f.directory.query().search);
  f.requests.expectNone((request) => request.url.startsWith('/api/'));
});
