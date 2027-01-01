import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:quran_circles/core/network/api_client.dart';
import 'package:quran_circles/core/network/session_api.dart';
import 'package:quran_circles/features/auth/models/account.dart';
import 'package:quran_circles/features/auth/repositories/auth_repository.dart';
import 'package:quran_circles/features/study/services/study_api.dart';
import 'package:quran_circles/features/study/repositories/study_repository.dart';
import 'package:quran_circles/features/study/models/scope.dart';
import 'package:quran_circles/features/attendance/services/attendance_api.dart';
import 'package:quran_circles/features/attendance/repositories/attendance_repository.dart';
import 'package:quran_circles/features/records/models/record.dart';
import 'package:quran_circles/features/records/services/records_api.dart';
import 'package:quran_circles/features/records/repositories/records_repository.dart';
import 'package:quran_circles/features/reports/services/report_api.dart';
import 'package:quran_circles/features/reports/repositories/report_repository.dart';
import 'package:quran_circles/features/inbox/services/inbox_api.dart';
import 'package:quran_circles/features/inbox/repositories/inbox_repository.dart';
import 'package:quran_circles/shared/dates.dart';
import 'package:quran_circles/features/records/viewmodels/editor_model.dart';

Future<void> checkLearning(
  ApiClient client,
  AuthRepository auth,
  Role role,
) async {
  final session = SessionApi(client, auth);
  final t = CancelToken();
  final study = StudyRepository(StudyApi(session));
  late Learner learner;
  if (role == Role.teacher) {
    final circle = (await study.circles(false, 1, t)).items.single;
    expect((await study.schedules(1, t)).items.length, 7);
    final circleReport = ReportRepository(
      ReportApi(session),
      circle.mosque,
      circleId: circle.id,
    );
    expect((await circleReport.read('students', {}, t)).ids.length, 2);
    final students = (await study.roster(circle, '', 1, t)).items;
    learner = students.firstWhere((s) => s.name == 'طالب أ');
    expect((await study.contacts(learner, t)).single.role, 'Guardian');
    expect(
      await study.contacts(students.firstWhere((s) => s.id != learner.id), t),
      isEmpty,
    );
    final board = AttendanceRepository(AttendanceApi(session, circle));
    final date = day(damascusToday());
    final data = await board.board(date, 1, t);
    expect(data.writable, isTrue);
    data.rows.items.firstWhere((r) => r.student == learner.id).status = 2;
    expect(data.changes.length, 1);
    await board.save(date, data);
    final updated = await board.board(date, 1, t);
    expect(updated.rows.items.singleWhere((s) => s.status != null).status, 2);
    await expectLater(
      board.save(date, data),
      throwsA(isA<ApiFailure>().having((e) => e.status, 'status', 409)),
    );
    final absent = updated.rows.items.firstWhere(
      (s) => s.student == learner.id,
    );
    absent.status = 1;
    await board.save(date, updated);
  } else if (role == Role.guardian) {
    learner = (await study.children(1, t)).items.single;
    expect(
      (await study.contacts(learner, t)).map((e) => e.role),
      containsAll(['Teacher', 'MosqueAdmin']),
    );
    final preview = await study.family(learner, t);
    expect(preview.recitation?.rating, 'جيد جداً');
    expect(preview.homework.single.heading, contains('الجزء 1'));
    expect(preview.absence, isNull);
    final wrongMosque = Learner(
      Role.guardian,
      learner.id,
      learner.name,
      '4bb44f3f-cdab-40ba-9899-eddc7ce55b4b',
    );
    expect(await study.contacts(wrongMosque, t), isEmpty);
    final inbox = InboxRepository(InboxApi(session));
    expect(await inbox.count(t), greaterThan(0));
    final first = (await inbox.page(1, true, t)).items.first;
    expect((await inbox.one(first.id, t)).read, isFalse);
    await inbox.mark(first.id);
    expect((await inbox.one(first.id, t)).read, isTrue);
    await inbox.mark(null);
    expect(await inbox.count(t), 0);
  } else {
    learner = await study.own(t);
    await expectLater(
      study.contacts(learner, t),
      throwsA(isA<ApiFailure>().having((e) => e.status, 'status', 403)),
    );
  }
  for (final kind in RecordKind.values) {
    if (kind == RecordKind.attendance && learner.teacher) continue;
    final repo = RecordsRepository(RecordsApi(session, learner, kind));
    final exam = kind == RecordKind.exam;
    if (learner.teacher) {
      final editor = EditorModel(repo, kind, null);
      editor.fields.addAll({
        'title': 'اختبار',
        'juzNumber': '1',
        'fromPage': '1',
        'toPage': '2',
      });
      if (kind == RecordKind.recitation) editor.selectRating(2);
      if (exam) {
        editor.result = 1;
        editor.questions.single
          ..max = '10'
          ..score = '9';
      }
      final payload = editor.payload();
      await repo.save(null, payload);
      editor.dispose();
      final added = await repo.one((await repo.list(1, t)).items.single.id, t);
      expect(added.editable, isTrue);
      final edit = EditorModel(repo, kind, added);
      edit.fields[kind == RecordKind.homework ? 'description' : 'notes'] =
          'تمت المراجعة';
      await repo.save(added, edit.payload());
      edit.dispose();
      await expectLater(
        repo.remove(added),
        throwsA(isA<ApiFailure>().having((e) => e.status, 'status', 409)),
      );
      await repo.remove(await repo.one(added.id, t));
      expect((await repo.list(1, t)).items, isEmpty);
      await repo.save(null, payload);
    }
    final item = (await repo.list(1, t)).items.single;
    if (kind != RecordKind.attendance) {
      expect((await repo.one(item.id, t)).editable, learner.teacher);
    } else {
      expect(item.heading, 'حاضر');
      expect(await repo.attendanceSummary(t), contains('حضور 1'));
    }
  }
  expect((await study.summary(learner, t)).memorized, 2);
  final report = ReportRepository(
    ReportApi(session),
    learner.mosque,
    studentId: learner.id,
  );
  expect((await report.read('students', {}, t)).rows, isNotEmpty);
}
