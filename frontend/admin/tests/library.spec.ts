import '@angular/compiler';
import assert from 'node:assert/strict';
import { test } from 'node:test';
import {
  EnvironmentInjector,
  Injector,
  createEnvironmentInjector,
  runInInjectionContext,
  ɵINJECTOR_SCOPE,
  provideZonelessChangeDetection,
} from '@angular/core';
import { provideHttpClient, withNoXsrfProtection } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import {
  newUpload,
  AttachmentUploadComponent,
} from '../src/app/features/library/attachment-upload.component';
import { LibraryComponent } from '../src/app/features/library/library.component';
import { LibraryApiService } from '../src/app/features/library/library-api.service';
import { Lesson, movedIds } from '../src/app/features/library/library.models';

const path = '/api/v1/admin/library';
const lesson: Lesson = {
  id: 'l',
  title: 'المد',
  description: null,
  displayOrder: 0,
  version: 4,
  categoryId: 'c',
  isPublished: false,
};
const sections = ['a', 'b'].map((id, i) => ({
  id,
  contentId: 'l',
  title: id,
  displayOrder: i + 1,
  version: 2,
  body: null,
}));

function setup(t: import('node:test').TestContext) {
  const root = createEnvironmentInjector(
    [
      { provide: ɵINJECTOR_SCOPE, useValue: 'root' },
      provideZonelessChangeDetection(),
      provideHttpClient(withNoXsrfProtection()),
      provideHttpClientTesting(),
    ],
    Injector.NULL as EnvironmentInjector,
  );
  const requests = root.get(HttpTestingController);
  t.after(() => {
    try {
      requests.verify();
    } finally {
      root.destroy();
    }
  });
  function component() {
    const view = runInInjectionContext(root, () => new LibraryComponent());
    requests
      .expectOne(path + '/categories')
      .flush([{ id: 'c', name: 'التجويد', isActive: true, version: 1, displayOrder: 0 }]);
    requests
      .expectOne((r) => r.url === path + '/contents')
      .flush({ items: [lesson], page: 1, totalCount: 1, pageSize: 30 });
    return view;
  }
  const upload = () => {
    const dialog = runInInjectionContext(root, () => new AttachmentUploadComponent());
    Object.defineProperty(dialog, 'section', { value: () => sections[0] });
    dialog.ngOnInit();
    return dialog;
  };
  return { requests, component, upload, api: root.get(LibraryApiService) };
}

test('library: reordering does not mutate the displayed sections before the server confirms', () => {
  assert.deepEqual(movedIds(sections, 0, 1), ['b', 'a']);
  assert.deepEqual(
    sections.map((x) => x.id),
    ['a', 'b'],
  );
  assert.equal(movedIds(sections, 1, 1), null);
  assert.equal(movedIds(sections, 0, -1), null);
});
test('library: draft filter sends false explicitly and keeps the selected category', (t) => {
  const { requests, api } = setup(t);
  api.contents('c', '  تجويد  ', 'draft', { page: 2, pageSize: 30 }).subscribe();
  const r = requests.expectOne((req) => req.url === path + '/contents');
  assert.equal(r.request.params.get('isPublished'), 'false');
  assert.equal(r.request.params.get('categoryId'), 'c');
  assert.equal(r.request.params.get('search'), 'تجويد');
  assert.equal(r.request.params.get('page'), '2');
  r.flush({});
});
test('library: creation saves only a draft, duplicate save is ignored on an uncertain result', (t) => {
  const { requests, component } = setup(t);
  const view = component();
  view.edit({ kind: 'lesson', categoryId: 'c' });
  const values = { title: 'المد', text: null, displayOrder: 0, categoryId: 'c' };
  view.save(values);
  view.save(values);
  const r = requests.expectOne(path + '/contents');
  assert.equal(r.request.method, 'POST');
  assert.deepEqual(r.request.body, {
    title: 'المد',
    categoryId: 'c',
    description: null,
    displayOrder: 0,
  });
  r.flush({}, { status: 500, statusText: 'Unknown' });
  assert.equal(view.page(), null);
  assert.equal(view.editor(), null);
  assert.ok(view.failure());
  view.save(values);
});
test('library: publishing requires confirmation and stale preview is discarded on conflict', (t) => {
  const { requests, component } = setup(t);
  const view = component();
  view.open('l');
  requests.expectOne(path + '/categories').flush([]);
  requests.expectOne(path + '/contents/l').flush(lesson);
  requests.expectOne(path + '/contents/l/sections').flush(sections);
  view.publish(lesson);
  requests.expectNone(path + '/contents/l/publish');
  view.confirmation()!.action();
  const r = requests.expectOne(path + '/contents/l/publish');
  assert.deepEqual(r.request.body, { version: 4 });
  r.flush({}, { status: 409, statusText: 'Conflict' });
  assert.equal(view.lesson(), null);
  assert.equal(view.failure()?.status, 409);
  assert.deepEqual(view.sections(), []);
});
test('library: section mutations use the matching parent or section version', (t) => {
  const { requests, api } = setup(t);
  api.reorder(lesson, ['b', 'a']).subscribe();
  const order = requests.expectOne(path + '/contents/l/sections/order');
  assert.equal(order.request.method, 'PUT');
  assert.deepEqual(order.request.body, { contentVersion: 4, sectionIds: ['b', 'a'] });
  order.flush(null);
  api.remove('sections', sections[1]).subscribe();
  const deletion = requests.expectOne(path + '/sections/b');
  assert.equal(deletion.request.method, 'DELETE');
  assert.deepEqual(deletion.request.body, { version: 2 });
  deletion.flush(null);
});

test('media: one operation id per selection and retries only failed files', (t) => {
  const { upload, requests } = setup(t);
  const view = upload();
  const source = new File(['example'], 'example.mp3', { type: 'audio/mpeg' });
  const rows = [newUpload(source), newUpload(source), newUpload(source)];
  assert.notEqual(rows[0].uploadId, rows[1].uploadId);
  view.rows.set(rows);
  view.start();
  view.start();
  const url = path + '/sections/a/attachments';
  const first = requests.expectOne(url);
  assert.equal(first.request.headers.get('X-Record-Version'), '2');
  assert.equal(first.request.headers.get('X-Upload-Id'), rows[0].uploadId);
  first.flush({ sectionVersion: 5, created: true });
  const second = requests.expectOne(url);
  assert.equal(second.request.headers.get('X-Record-Version'), '5');
  second.flush({}, { status: 503, statusText: 'unavailable' });
  assert.deepEqual(
    view.rows().map((x) => x.state),
    ['saved', 'failed', 'ready'],
  );
  view.retry(view.rows()[0]);
  requests.expectNone(url);
  const failed = view.rows()[1];
  view.retry(failed);
  view.retry(failed);
  const retry = requests.expectOne(url);
  assert.equal(retry.request.headers.get('X-Upload-Id'), rows[1].uploadId);
  retry.flush({ sectionVersion: 6, created: false });
  const third = requests.expectOne(url);
  assert.equal(third.request.headers.get('X-Record-Version'), '6');
  assert.equal(third.request.headers.get('X-Upload-Id'), rows[2].uploadId);
  third.flush({ sectionVersion: 7, created: true });
  assert.deepEqual(
    view.rows().map((x) => x.state),
    ['saved', 'saved', 'saved'],
  );
});
test('media: empty and unsupported files never enter the queue', () => {
  assert.equal(newUpload(new File([], 'x.mp3')).state, 'invalid');
  assert.equal(newUpload(new File(['X'], 'x.svg')).state, 'invalid');
});
test('media: cover failure preserves created lesson without repeating POST', (t) => {
  const { component, requests } = setup(t);
  const view = component();
  view.edit({ kind: 'lesson', categoryId: 'c' });
  view.save({
    title: 'المد',
    text: null,
    displayOrder: 0,
    categoryId: 'c',
    image: new File(['x'], 'cover.png'),
  });
  requests.expectOne(path + '/contents').flush(lesson);
  const cover = requests.expectOne(path + '/contents/l/cover');
  assert.equal(cover.request.method, 'PUT');
  assert.equal(cover.request.headers.get('X-Record-Version'), '4');
  cover.flush({}, { status: 415, statusText: 'unsupported' });
  requests.expectOne(path + '/categories').flush([]);
  requests.expectOne(path + '/contents/l').flush(lesson);
  requests.expectOne(path + '/contents/l/sections').flush([]);
  assert.ok(view.mediaError());
  assert.equal(view.lesson()?.id, lesson.id);
  assert.equal(view.editor(), null);
});
test('media: private audio requests a bounded range from the admin endpoint', (t) => {
  const { api, requests } = setup(t);
  api.audioRange('part', 500, 999).subscribe();
  const part = requests.expectOne(path + '/attachments/part/file');
  assert.equal(part.request.headers.get('Range'), 'bytes=500-999');
  part.flush(new ArrayBuffer(500), { status: 206, statusText: 'Partial Content' });
});
