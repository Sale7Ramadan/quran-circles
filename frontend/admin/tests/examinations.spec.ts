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
import { ExaminationEditorComponent } from '../src/app/features/examinations/examination-editor.component';
import { ExaminationListComponent } from '../src/app/features/examinations/examination-list.component';
import {
  examinationBody,
  recordForm,
  scoresValid,
} from '../src/app/features/examinations/examination-form';
import { Examination } from '../src/app/features/examinations/examinations.models';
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
const enrollment = {
  id: 'enroll-a',
  studentId: student.id,
  membershipId: student.membershipId,
  mosqueId: 'mosque-a',
  mosqueName: 'جامع أ',
  circleId: 'circle-a',
  circleName: 'حلقة أ',
  isCircleActive: true,
  isMosqueActive: true,
  enrolledAt: '2026-12-01T00:00:00Z',
  endedAt: null,
};
const circle = {
  id: 'circle-a',
  mosqueId: 'mosque-a',
  name: 'حلقة أ',
  description: null,
  gender: 1 as const,
  levelId: null,
  isActive: true,
  createdAt: '2026-12-01T00:00:00Z',
  updatedAt: null,
  version: 3,
};
const assignment = {
  id: 'assignment-a',
  teacherId: 'teacher-a',
  teacherMosqueId: 'tm-a',
  fullName: 'معلم أ',
  isAccountActive: true,
  assignedAt: '2026-12-01T00:00:00Z',
  endedAt: null,
};
const exam: Examination = {
  id: 'exam-a',
  studentId: student.id,
  studentName: student.fullName,
  mosqueId: 'mosque-a',
  circleId: 'circle-a',
  circleName: 'حلقة أ',
  enrollmentId: enrollment.id,
  assignmentId: assignment.id,
  teacherId: assignment.teacherId,
  teacherName: assignment.fullName,
  title: 'اختبار الجزء الثاني',
  examinationAt: '2026-12-13T14:00:00Z',
  result: 1,
  notes: 'جيد',
  percentage: 83.33,
  questionCount: 2,
  isClosed: false,
  version: 21,
  createdAt: '2026-12-13T14:00:00Z',
  updatedAt: null,
  questions: [
    {
      id: 'q1',
      questionNumber: 1,
      questionText: null,
      maxScore: 30,
      obtainedScore: 25,
      notes: null,
    },
    {
      id: 'q2',
      questionNumber: 2,
      questionText: null,
      maxScore: 70,
      obtainedScore: 60,
      notes: null,
    },
  ],
};
const path = '/api/v1/mosques/mosque-a/students';
const cpath = '/api/v1/mosques/mosque-a/circles/circle-a';
const fixtures: {
  root: EnvironmentInjector;
  child: EnvironmentInjector;
  requests: HttpTestingController;
}[] = [];
function fixture(id: string | null = student.id, examId: string | null = exam.id) {
  const account = signal<AuthUser | null>({
    userId: 'actor',
    userName: 'admin',
    sessionId: 'session-a',
    role: 'SuperAdmin',
    scope: 'global',
  });
  const auth = {
    user: account.asReadonly(),
    isAdministrator: computed(() => true),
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
  const params = new BehaviorSubject(
    convertToParamMap({
      ...(id ? { id } : {}),
      ...(examId ? { examId } : {}),
    }),
  );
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
  if (context.accountKey())
    context.select({ id: 'mosque-a', name: 'جامع أ', isActive: true }, context.accountKey()!);
  const f = {
    root,
    child,
    context,
    params,
    navigations,
    requests: root.get(HttpTestingController),
    make: <T>(factory: () => T) => runInInjectionContext(child, factory),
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
function flushEditor(f: Fixture, record: Examination | null = exam) {
  if (record) f.requests.expectOne(`${path}/${student.id}/examinations/${record.id}`).flush(record);
  f.requests.expectOne(path + '/' + student.id).flush(student);
  f.requests.expectOne(path + '/' + student.id + '/enrollments/current').flush({ enrollment });
  f.requests.expectOne(cpath).flush(circle);
  f.requests.expectOne(cpath + '/teacher').flush({ version: 9, teacher: assignment });
}
async function editor(record: Examination | null = exam) {
  const f = fixture(student.id, record?.id ?? null);
  const view = f.make(() => new ExaminationEditorComponent());
  await tick();
  flushEditor(f, record);
  return { f, view };
}

test('both scores must be whole numbers and a zero earned score is valid', () => {
  assert.equal(
    scoresValid({
      questionNumber: 1,
      questionText: '',
      maxScore: null,
      obtainedScore: null,
      notes: '',
    }),
    false,
  );
  assert.equal(
    scoresValid({
      questionNumber: 1,
      questionText: '',
      maxScore: 10,
      obtainedScore: null,
      notes: '',
    }),
    false,
  );
  assert.equal(
    scoresValid({
      questionNumber: 1,
      questionText: '',
      maxScore: 10,
      obtainedScore: 11,
      notes: '',
    }),
    false,
  );
  const question = recordForm(exam).questions[0];
  assert.equal(scoresValid({ ...question, maxScore: 1, obtainedScore: 0 }), true);
  assert.equal(scoresValid({ ...question, maxScore: 0.5, obtainedScore: 0 }), false);
  assert.equal(scoresValid({ ...question, maxScore: 1, obtainedScore: 0.5 }), false);
  const body = examinationBody(recordForm(exam), exam);
  assert.equal(body.questions.length, 2);
  assert.equal(body.result, 1);
});
test('examination list loads summaries and applies result filter', async () => {
  const f = fixture(student.id, null);
  const view = f.make(() => new ExaminationListComponent());
  await tick();
  f.requests.expectOne(path + '/' + student.id).flush(student);
  f.requests
    .expectOne((r) => r.url === `${path}/${student.id}/examinations`)
    .flush({
      items: [exam],
      page: 1,
      pageSize: 30,
      totalCount: 1,
      totalPages: 1,
      hasNextPage: false,
      hasPreviousPage: false,
    });
  view.filters.controls.result.setValue('2');
  view.apply();
  f.requests.expectOne(path + '/' + student.id).flush(student);
  const list = f.requests.expectOne((r) => r.url === `${path}/${student.id}/examinations`);
  assert.equal(list.request.params.get('result'), '2');
  list.flush({
    items: [],
    page: 1,
    pageSize: 30,
    totalCount: 0,
    totalPages: 0,
    hasNextPage: false,
    hasPreviousPage: false,
  });
});
test('create demands scores and never trusts client source ids', async () => {
  const { f, view } = await editor(null);
  view.form.controls.title.setValue('اختبار جديد');
  assert.equal(view.questions.at(0).controls.maxScore.value, 1);
  view.save();
  f.requests.expectNone((r) => r.method === 'POST');
  view.questions.at(0).controls.obtainedScore.setValue(0);
  view.save();
  const req = f.requests.expectOne(`${path}/${student.id}/examinations`);
  assert.equal(req.request.method, 'POST');
  assert.equal(req.request.body.title, 'اختبار جديد');
  assert.equal(req.request.body.questions.length, 1);
  assert.equal('studentId' in req.request.body, false);
  req.flush({ ...exam, id: 'exam-b', title: 'اختبار جديد' });
  await tick();
  assert.deepEqual(f.navigations[0], ['/students', student.id, 'examinations', 'exam-b']);
});
test('put replaces the exam with the original version and rejects invalid scores before write', async () => {
  const { f, view } = await editor();
  view.questions.at(0).controls.obtainedScore.setValue(40);
  view.save();
  f.requests.expectNone((r) => r.method === 'PUT');
  view.questions.at(0).controls.obtainedScore.setValue(25);
  view.form.controls.result.setValue(2);
  view.save();
  const req = f.requests.expectOne(`${path}/${student.id}/examinations/${exam.id}`);
  assert.equal(req.request.method, 'PUT');
  assert.equal(req.request.body.version, 21);
  assert.equal(req.request.body.result, 2);
  assert.equal(req.request.body.questions.length, 2);
  req.flush({ ...exam, result: 2, version: 22 });
});
test('stale examination version blocks rewrite until explicit reload', async () => {
  const { f, view } = await editor();
  view.form.controls.title.setValue('عنوان آخر');
  view.save();
  f.requests
    .expectOne(`${path}/${student.id}/examinations/${exam.id}`)
    .flush({}, { status: 409, statusText: 'Conflict' });
  await tick();
  view.save();
  f.requests.expectNone((r) => r.method === 'PUT');
  assert.equal(view.write.status().blocked, true);
});
test('closed examination stays readable and cannot be saved or deleted', async () => {
  const { f, view } = await editor({ ...exam, isClosed: true });
  assert.equal(view.canWrite(), false);
  view.save();
  view.askDelete();
  f.requests.expectNone((r) => r.method === 'PUT' || r.method === 'DELETE');
});
test('mosque change clears examination state and ignores late writes', async () => {
  const { f, view } = await editor();
  view.form.controls.title.setValue('عنوان آخر');
  view.save();
  const old = f.requests.expectOne(`${path}/${student.id}/examinations/${exam.id}`);
  f.context.clear();
  old.flush(exam);
  assert.equal(view.read.value(), null);
  assert.equal(view.canWrite(), false);
});
