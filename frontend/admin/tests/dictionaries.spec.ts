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
import { AuthService } from '../src/app/core/auth/auth.service';
import { AccessSession, AuthUser } from '../src/app/core/auth/auth.models';
import { MosqueContextService } from '../src/app/core/mosque-context.service';
import { EducationLevelsComponent } from '../src/app/features/education-levels/education-levels.component';
import { formatDamascusDate } from '../src/app/shared/damascus-date.pipe';
import { CircleLevelsComponent } from '../src/app/features/circle-levels/circle-levels.component';

const fixtures: {
  root: EnvironmentInjector;
  child: EnvironmentInjector;
  requests: HttpTestingController;
}[] = [];
const education = {
  id: 7,
  name: 'ثانوي',
  displayOrder: 3,
  isActive: true,
  createdAt: '2026-12-01T00:00:00Z',
  updatedAt: null,
  version: 14,
};
const circle = {
  id: 'level-a',
  mosqueId: 'mosque-a',
  name: 'مبتدئ',
  description: 'وصف',
  displayOrder: 2,
  isActive: true,
  createdAt: '2026-12-01T00:00:00Z',
  updatedAt: null,
  version: 14,
};
function fixture(role: AuthUser['role'] = 'SuperAdmin', withMosque = true) {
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
  const root = createEnvironmentInjector(
    [
      { provide: ɵINJECTOR_SCOPE, useValue: 'root' },
      provideZonelessChangeDetection(),
      provideHttpClient(withNoXsrfProtection()),
      provideHttpClientTesting(),
      { provide: AuthService, useValue: auth },
    ],
    Injector.NULL as EnvironmentInjector,
  );
  const child = createEnvironmentInjector([], root);
  const context = root.get(MosqueContextService);
  if (withMosque && context.accountKey())
    context.select({ id: 'mosque-a', name: 'جامع أ', isActive: true }, context.accountKey()!);
  const f = {
    root,
    child,
    account,
    context,
    requests: root.get(HttpTestingController),
    make: <T>(factory: () => T) => runInInjectionContext(child, factory),
    switchAccount() {
      account.set({ ...account()!, userId: 'other', sessionId: 'session-b' });
    },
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
function page(f: Fixture, kind: 'education' | 'circle') {
  if (kind === 'education') {
    const view = f.make(() => new EducationLevelsComponent());
    return {
      view,
      path: '/api/v1/education-levels',
      id: education.id,
      source: education,
      pick: () => view.edit(education),
    };
  }
  const view = f.make(() => new CircleLevelsComponent());
  return {
    view,
    path: '/api/v1/mosques/mosque-a/circle-levels',
    id: circle.id,
    source: circle,
    pick: () => view.edit(circle),
  };
}
async function loaded(f: Fixture, kind: 'education' | 'circle') {
  const result = page(f, kind);
  await tick();
  f.requests.expectOne(result.path).flush([result.source]);
  if (kind === 'education' && f.account()?.role === 'MosqueAdmin') {
    f.requests.expectOne(result.path + '/permissions').flush({ canWrite: false });
  }
  return result;
}
for (const kind of ['education', 'circle'] as const) {
  test(`${kind}: lookup is a direct server array without paging or sorting in the client`, async () => {
    const f = fixture();
    const p = page(f, kind);
    await tick();
    const request = f.requests.expectOne(p.path);
    assert.equal(request.request.params.keys().length, 0);
    request.flush([p.source]);
    assert.equal(p.view.rows().length, 1);
  });
  test(`${kind}: create sends name/order only plus the circle description and reloads after success`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.view.form.controls.name.setValue(' جديد ');
    p.view.form.controls.displayOrder.setValue(0);
    p.view.save();
    const request = f.requests.expectOne(p.path);
    assert.equal(request.request.method, 'POST');
    assert.deepEqual(
      request.request.body,
      kind === 'circle'
        ? { name: 'جديد', description: null, displayOrder: 0 }
        : { name: 'جديد', displayOrder: 0 },
    );
    request.flush({ ...p.source, name: 'جديد' });
    f.requests.expectOne(p.path).flush([{ ...p.source, name: 'جديد' }]);
    assert.equal(p.view.base()?.name, 'جديد');
  });
  test(`${kind}: patch retains original version and sends changed fields only`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.pick();
    p.view.form.controls.name.setValue('اسم محدث');
    p.view.save();
    const request = f.requests.expectOne(p.path + '/' + p.id);
    assert.equal(request.request.method, 'PATCH');
    assert.deepEqual(request.request.body, { version: 14, name: 'اسم محدث' });
    request.flush({ ...p.source, name: 'اسم محدث', version: 15 });
    f.requests.expectOne(p.path).flush([{ ...p.source, name: 'اسم محدث', version: 15 }]);
    assert.equal(p.view.base()?.version, 15);
  });
  test(`${kind}: used or changed item conflict does not replace its version or repeat delete`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.pick();
    p.view.requestAction('delete');
    p.view.confirmAction();
    const request = f.requests.expectOne(p.path + '/' + p.id);
    assert.equal(request.request.method, 'DELETE');
    assert.deepEqual(request.request.body, { version: 14 });
    request.flush({}, { status: 409, statusText: 'Conflict' });
    assert.equal(p.view.base()?.version, 14);
    p.view.requestAction('delete');
    p.view.confirmAction();
    assert.equal(p.view.write.status().blocked, true);
    p.view.reload();
    f.requests.expectOne(p.path).flush([{ ...p.source, version: 16 }]);
    assert.equal(p.view.base()?.version, 16);
    assert.equal(p.view.write.status().blocked, false);
  });
  test(`${kind}: delete needs an explicit current confirmation and does not send a version in URL`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.pick();
    p.view.confirmAction();
    f.requests.expectNone((r) => r.method === 'DELETE');
    p.view.requestAction('delete');
    p.view.cancelAction();
    p.view.confirmAction();
    f.requests.expectNone((r) => r.method === 'DELETE');
    p.view.requestAction('delete');
    p.view.confirmAction();
    const request = f.requests.expectOne(p.path + '/' + p.id);
    assert.deepEqual(request.request.body, { version: 14 });
    assert.equal(request.request.params.keys().length, 0);
    request.flush(null);
    f.requests.expectOne(p.path).flush([]);
    assert.equal(p.view.base(), null);
  });
  test(`${kind}: activation is versioned and rereads current state after 204`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.pick();
    p.view.requestAction('toggle');
    p.view.confirmAction();
    const request = f.requests.expectOne(p.path + '/' + p.id + '/deactivate');
    assert.deepEqual(request.request.body, { version: 14 });
    request.flush(null);
    f.requests.expectOne(p.path).flush([{ ...p.source, isActive: false, version: 15 }]);
    assert.equal(p.view.base()?.isActive, false);
  });
  test(`${kind}: new selection cancels the previous record's confirmation`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.pick();
    p.view.requestAction('delete');
    p.view.startNew();
    assert.equal(p.view.action(), null);
    p.view.confirmAction();
  });
  test(`${kind}: an in-flight write prevents selecting another row or issuing another write`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.pick();
    p.view.form.controls.name.setValue('محدث');
    p.view.save();
    const request = f.requests.expectOne(p.path + '/' + p.id);
    p.view.startNew();
    p.view.save();
    assert.equal(p.view.base()?.id, p.id);
    request.flush({ ...p.source, version: 15 });
    f.requests.expectOne(p.path).flush([{ ...p.source, version: 15 }]);
  });
  test(`${kind}: uncertain create is blocked until an explicit read, without automatic resubmission`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.view.form.controls.name.setValue('جديد');
    p.view.save();
    f.requests.expectOne(p.path).error(new Event('error') as ProgressEvent);
    p.view.save();
    p.view.startNew();
    assert.equal(p.view.write.status().blocked, true);
    assert.equal(p.view.form.controls.name.value, 'جديد');
    p.view.reload();
    f.requests.expectOne(p.path).flush([p.source]);
    assert.equal(p.view.write.status().blocked, false);
  });
  test(`${kind}: changing account conceals rows/editor immediately and ignores late write results`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.pick();
    p.view.save();
    const old = f.requests.expectOne(p.path + '/' + p.id);
    f.switchAccount();
    assert.equal(p.view.rows().length, 0);
    assert.equal(p.view.base(), null);
    old.flush({ ...p.source, name: 'old account reply' });
    assert.equal(p.view.rows().length, 0);
    await tick();
    if (kind === 'education') f.requests.expectOne(p.path).flush([]);
    else assert.equal(f.context.selected(), null);
  });
  test(`${kind}: explicit false status filter reaches the API`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.view.filter({ target: { value: 'false' } } as unknown as Event);
    const request = f.requests.expectOne((r) => r.url === p.path);
    assert.equal(request.request.params.get('isActive'), 'false');
    request.flush([]);
    assert.equal(p.view.ready(), true);
  });
  test(`${kind}: 429 blocks filter, reload and writes until Retry-After`, async () => {
    const f = fixture();
    const p = page(f, kind);
    await tick();
    f.requests.expectOne(p.path).flush({}, { status: 429, statusText: 'Limited' });
    p.view.reload();
    p.view.filter({ target: { value: 'true' } } as unknown as Event);
    p.view.form.controls.name.setValue('جديد');
    p.view.save();
    assert.equal(p.view.write.status().blocked, true);
  });
  test(`${kind}: invalid order and blank names are rejected without HTTP`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    for (const number of [-1, 1.5, 2147483648, null]) {
      p.view.form.controls.name.setValue('صحيح');
      p.view.form.controls.displayOrder.setValue(number);
      p.view.save();
    }
    p.view.form.controls.name.setValue(' ');
    p.view.form.controls.displayOrder.setValue(0);
    p.view.save();
    assert.equal(p.view.form.invalid, true);
  });
  test(`${kind}: permission rejection hides the editor and does not repeat a mutation`, async () => {
    const f = fixture();
    const p = await loaded(f, kind);
    p.pick();
    p.view.save();
    f.requests.expectOne(p.path + '/' + p.id).flush({}, { status: 403, statusText: 'Forbidden' });
    assert.equal(p.view.rows().length, 0);
    assert.equal(p.view.ready(), false);
    assert.equal(p.view.base(), null);
    p.view.save();
    await tick();
  });
  for (const role of ['Teacher', 'Guardian', 'Student'] as const)
    test(`${kind}: no dictionary HTTP for ${role}`, async () => {
      const f = fixture(role);
      const p = page(f, kind);
      await tick();
      p.view.form.controls.name.setValue('test');
      p.view.save();
      p.view.confirmAction();
      assert.equal(p.view.ready(), false);
    });
}
test('date-only labels remain local dates and UTC instants display the Damascus day and time', () => {
  assert.equal(formatDamascusDate('2027-01-01'), '1 كانون الثاني 2027');
  const local = formatDamascusDate('2027-01-01T21:05:00.731464Z');
  assert.match(local, /^2 كانون الثاني 2027 · 12:05/);
  assert.equal(formatDamascusDate('not a date'), '—');
});

test('MosqueAdmin reads the shared dictionary when write permission is absent', async () => {
  const f = fixture('MosqueAdmin');
  const p = await loaded(f, 'education');
  p.pick();
  p.view.form.controls.name.setValue('attempt');
  p.view.save();
  p.view.requestAction('delete');
  p.view.confirmAction();
  assert.equal(p.view.canWrite(), false);
  assert.equal(p.view.rows().length, 1);
});
test('MosqueAdmin can add and rename education levels only when the server allows it', async () => {
  const f = fixture('MosqueAdmin');
  const p = page(f, 'education');
  await tick();
  f.requests.expectOne(p.path).flush([p.source]);
  f.requests.expectOne(p.path + '/permissions').flush({ canWrite: true });
  assert.equal(p.view.canWrite(), true);
  p.view.form.controls.name.setValue('مرحلة جديدة');
  const created = { ...education, id: 31, name: 'مرحلة جديدة' };
  p.view.save();
  const add = f.requests.expectOne({ url: p.path, method: 'POST' });
  add.flush(created);
  f.requests.expectOne(p.path).flush([education, created]);
  f.requests.expectOne(p.path + '/permissions').flush({ canWrite: true });
  p.view.form.controls.name.setValue('مرحلة محدّثة');
  p.view.save();
  const rename = f.requests.expectOne({ url: p.path + '/31', method: 'PATCH' });
  assert.deepEqual(rename.request.body, { name: 'مرحلة محدّثة', version: created.version });
  rename.flush({ ...created, name: 'مرحلة محدّثة' });
  f.requests.expectOne(p.path).flush([education, created]);
  f.requests.expectOne(p.path + '/permissions').flush({ canWrite: true });
  p.view.requestAction('delete');
  p.view.confirmAction();
  assert.equal(p.view.action(), null);
  f.requests.expectNone((request) => request.method === 'DELETE');
});

test('MosqueAdmin manages circle levels in the selected mosque', async () => {
  const f = fixture('MosqueAdmin');
  const p = await loaded(f, 'circle');
  p.pick();
  p.view.form.controls.name.setValue('محدث');
  p.view.save();
  f.requests.expectOne(p.path + '/' + p.id).flush({ ...circle, version: 15 });
  f.requests.expectOne(p.path).flush([{ ...circle, version: 15 }]);
});
test('no selected mosque produces no circle-level request', async () => {
  const f = fixture('SuperAdmin', false);
  const view = f.make(() => new CircleLevelsComponent());
  await tick();
  view.form.controls.name.setValue('مستوى');
  view.save();
  assert.equal(view.scope(), null);
  assert.equal(view.rows().length, 0);
});
test('changing mosque cancels its list request and never shows its rows in the new mosque', async () => {
  const f = fixture();
  const view = f.make(() => new CircleLevelsComponent());
  await tick();
  const old = f.requests.expectOne('/api/v1/mosques/mosque-a/circle-levels');
  f.context.select({ id: 'mosque-b', name: 'جامع ب', isActive: true }, f.context.accountKey()!);
  assert.equal(view.rows().length, 0);
  await tick();
  assert.equal(old.cancelled, true);
  f.requests.expectOne('/api/v1/mosques/mosque-b/circle-levels').flush([]);
});
test('a write for the previous mosque cannot refresh or change the new mosque', async () => {
  const f = fixture();
  const p = await loaded(f, 'circle');
  p.pick();
  p.view.save();
  const old = f.requests.expectOne(p.path + '/' + p.id);
  f.context.select({ id: 'mosque-b', name: 'جامع ب', isActive: true }, f.context.accountKey()!);
  assert.equal(p.view.base(), null);
  old.flush({ ...circle, name: 'old response' });
  await tick();
  f.requests.expectOne('/api/v1/mosques/mosque-b/circle-levels').flush([]);
  assert.equal(p.view.rows().length, 0);
});
test('circle PATCH clears description with null without sending read-only mosqueId', async () => {
  const f = fixture();
  const view = f.make(() => new CircleLevelsComponent());
  await tick();
  f.requests.expectOne('/api/v1/mosques/mosque-a/circle-levels').flush([circle]);
  view.edit(circle);
  view.form.controls.description.setValue('');
  view.save();
  const request = f.requests.expectOne('/api/v1/mosques/mosque-a/circle-levels/level-a');
  assert.deepEqual(request.request.body, { version: 14, description: null });
  request.flush({ ...circle, description: null, version: 15 });
  f.requests
    .expectOne('/api/v1/mosques/mosque-a/circle-levels')
    .flush([{ ...circle, description: null, version: 15 }]);
});
test('circle scope denial clears selection but preserves a non-sensitive explanation', async () => {
  const f = fixture();
  const view = f.make(() => new CircleLevelsComponent());
  await tick();
  f.requests
    .expectOne('/api/v1/mosques/mosque-a/circle-levels')
    .flush({}, { status: 404, statusText: 'Not Found' });
  await tick();
  assert.equal(f.context.selected(), null);
  assert.ok(view.scopeNotice());
  assert.equal(view.rows().length, 0);
});
test('destroying the dictionary page cancels its list request', async () => {
  const f = fixture();
  f.make(() => new EducationLevelsComponent());
  await tick();
  const request = f.requests.expectOne('/api/v1/education-levels');
  f.child.destroy();
  assert.equal(request.cancelled, true);
});
