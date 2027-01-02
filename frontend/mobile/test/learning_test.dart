import 'dart:async';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:quran_circles/core/network/api_client.dart';
import 'package:quran_circles/core/network/session_api.dart';
import 'package:quran_circles/features/auth/models/account.dart';
import 'package:quran_circles/features/attendance/models/board.dart';
import 'package:quran_circles/features/inbox/models/inbox_item.dart';
import 'package:quran_circles/features/records/models/record.dart';
import 'package:quran_circles/features/records/repositories/records_repository.dart';
import 'package:quran_circles/features/records/viewmodels/editor_model.dart';
import 'package:quran_circles/features/study/models/scope.dart';
import 'package:quran_circles/shared/load_model.dart';
import 'package:quran_circles/shared/dates.dart';

class _LostReply extends Fake implements RecordsRepository {
  int calls = 0;
  @override
  Future<StudyRecord?> save(StudyRecord? record, Json data) async {
    calls++;
    throw const ApiFailure('timeout');
  }
}

void main() {
  test('Arabic and Persian keyboard digits and decimal separator', () {
    expect(normalizeNumber('٠١٢٣٤٥٦٧٨٩'), '0123456789');
    expect(normalizeNumber('۱۲٫۵'), '12.5');
  });
  test(
    'rating is required even for ungraded legacy records; old text stays read only',
    () {
      final old = StudyRecord(RecordKind.recitation, {
        'juzNumber': 1,
        'fromPage': 3,
        'toPage': 4,
        'memorizationText': 'قديم',
        'rating': null,
        'recitationAt': '2026-03-01T22:00:00.123456Z',
      }, const Learner(Role.teacher, 's', 'أحمد', 'm'));
      final vm = EditorModel(_LostReply(), RecordKind.recitation, old);
      expect(old.rating, 'غير مقيّم');
      expect(vm.payload, throwsFormatException);
      vm.selectRating(4);
      expect(vm.payload()['rating'], 4);
      expect(vm.payload().containsKey('memorizationText'), false);
      expect(vm.selectedDate, DateTime(2026, 3, 2));
      vm.setDate(DateTime(2026, 3, 2));
      expect(vm.payload()['recitationAt'], old.date);
      vm.dispose();
    },
  );
  for (final kind in [
    RecordKind.exam,
    RecordKind.recitation,
    RecordKind.revision,
  ]) {
    test('calendar day without time picker for ${kind.name}', () {
      final vm = EditorModel(_LostReply(), kind, null)
        ..result = 1
        ..selectRating(1);
      vm.fields.addAll({
        'juzNumber': '1',
        'fromPage': '1',
        'toPage': '2',
        'title': 'اختبار',
      });
      if (kind == RecordKind.exam) vm.questions.single.score = '0';
      expect(vm.selectedDate, damascusToday());
      expect(vm.payload().containsKey(kind.timeKey), false);
      final past = DateTime(2024, 2, 29);
      vm.setDate(past);
      expect(studyDay(vm.payload()[kind.timeKey]), past);
      vm.dispose();
    });
  }
  test('a superseded read never overwrites the newer learner', () async {
    final pending = Completer<int>();
    final model = PageModel<int>(
      (page, ct) async =>
          PageData([page == 1 ? await pending.future : 2], page, 2, 2),
    );
    final old = model.load();
    await model.move(2);
    pending.complete(1);
    await old;
    expect(model.value!.items, [2]);
    model.dispose();
  });
  test(
    'closed records and prior assignments and enrollments are read only',
    () {
      final c = Circle.from({
        'circleId': 'c',
        'circleName': 'x',
        'mosqueId': 'm',
        'mosqueName': 'y',
        'assignmentId': 'a',
        'isCircleActive': true,
        'isMosqueActive': true,
      });
      final student = Learner(
        Role.teacher,
        's',
        'name',
        'm',
        circle: c,
        enrollment: 'e',
        enabled: true,
      );
      final record = {
        'isClosed': false,
        'assignmentId': 'a',
        'enrollmentId': 'e',
      };
      expect(student.editable(record), isTrue);
      for (final change in [
        {'isClosed': true},
        {'assignmentId': 'old'},
        {'enrollmentId': 'old'},
      ]) {
        expect(student.editable({...record, ...change}), isFalse);
      }
      expect(
        const Learner(Role.guardian, 's', 'name', 'm').editable(record),
        isFalse,
      );
    },
  );
  test('attendance defaults preserve saved and locked rows', () {
    final board = Board.from({
      'canWrite': true,
      'students': {
        'page': 1,
        'totalPages': 1,
        'totalCount': 4,
        'items': [
          {
            'studentId': 'a',
            'studentName': 'A',
            'status': 1,
            'version': 5,
            'notes': 'old',
            'canWrite': true,
          },
          {'studentId': 'b', 'studentName': 'B', 'canWrite': true},
          {
            'studentId': 'd',
            'studentName': 'D',
            'status': 2,
            'version': 6,
            'canWrite': true,
          },
          {
            'studentId': 'c',
            'studentName': 'C',
            'isClosed': true,
            'canWrite': false,
          },
        ],
      },
    });
    expect(board.counts, (present: 2, absent: 1, excused: 0, unmarked: 1));
    expect(board.hasEdits, isFalse);
    expect(board.changes, [
      {'studentId': 'b', 'status': 1},
    ]);

    board.rows.items.first.notes = '';
    board.rows.items[1].status = 3;
    expect(board.hasEdits, isTrue);
    expect(board.counts, (present: 1, absent: 1, excused: 1, unmarked: 1));
    expect(board.changes, [
      {'studentId': 'a', 'version': 5, 'status': 1, 'notes': null},
      {'studentId': 'b', 'status': 3},
    ]);

    final readOnly = Board.from({
      'canWrite': false,
      'students': {
        'page': 1,
        'totalPages': 1,
        'totalCount': 1,
        'items': [
          {'studentId': 'b', 'studentName': 'B', 'canWrite': true},
        ],
      },
    });
    expect(readOnly.counts.unmarked, 1);
    expect(readOnly.changes, isEmpty);
  });
  test('dates use a 12-hour clock at midnight, noon and in the afternoon', () {
    String at(int hour) =>
        dateLabel(DateTime(2026, 12, 1, hour, 5).toIso8601String());
    expect(at(0), '1 كانون الأول 2026 · 12:05 صباحاً');
    expect(at(12), '1 كانون الأول 2026 · 12:05 مساءً');
    expect(at(17), '1 كانون الأول 2026 · 5:05 مساءً');
  });
  test(
    'exam requires whole scores, supports zero and rejects duplicate question numbers',
    () {
      final vm = EditorModel(_LostReply(), RecordKind.exam, null)..result = 1;
      vm.fields['title'] = 'اختبار';
      final q = vm.questions.first;
      q.max = '10';
      expect(vm.payload, throwsFormatException);
      q.score = '11';
      expect(vm.payload, throwsFormatException);
      q.score = '9.25';
      expect(vm.payload, throwsFormatException);
      q.score = '9';
      vm.addQuestion();
      expect(vm.questions.last.max, '1');
      vm.questions.last.score = '0';
      vm.questions.last.number = '1';
      expect(vm.payload, throwsFormatException);
      vm.questions.last.number = '2';
      expect(vm.payload()['questions'][0]['obtainedScore'], 9);
      expect(vm.payload()['questions'][1]['obtainedScore'], 0);
      expect(vm.examPreview?.scores, (maximum: 11, earned: 9));
      expect(vm.examPreview?.percentage, 82);
      vm.questions.last.score = '2';
      expect(vm.examPreview, isNull);
      expect(vm.questions.last.earnedError, 'المحصّلة أكبر من الدرجة العظمى.');
    },
  );
  test('revision sends a selected evaluation and can clear it', () {
    final vm = EditorModel(_LostReply(), RecordKind.revision, null);
    vm.fields.addAll({'juzNumber': '1', 'fromPage': '2', 'toPage': '4'});
    vm.selectRating(2);
    expect(vm.payload()['rating'], 2);
    vm.selectRating(null);
    expect(vm.payload()['rating'], isNull);
  });
  test('date-only homework and ambiguous outcome block replay', () async {
    final repo = _LostReply();
    final vm = EditorModel(repo, RecordKind.homework, null)
      ..due = DateTime(2020, 2, 1);
    vm.fields.addAll({'juzNumber': '1', 'fromPage': '2', 'toPage': '4'});
    expect(vm.payload()['dueDate'], '2020-02-01');
    expect(await vm.submit(), isFalse);
    expect(vm.review, isTrue);
    await vm.submit();
    expect(repo.calls, 1);
  });
  test('push accepts only notification identifiers', () {
    expect(InboxItem.pushId('https://example.org/'), isNull);
    expect(InboxItem.pushId('e503be55-61c8-47af-b8cb-c18fd23f7dc2'), isNotNull);
  });
  test(
    'contacts cannot choose a destination domain or inject URL parameters',
    () {
      Uri? link(String number) =>
          Contact.from({'role': 'Teacher', 'phoneNumber': number}).whatsapp;
      expect(link('https://other.test'), isNull);
      expect(link('00963000000000?text=a'), isNull);
      expect(link('0999000000'), isNull);
      expect(link('+963 999 000 000').toString(), 'https://wa.me/963999000000');
    },
  );
  test('audio URLs stay on the HTTPS API without bearer or cross-host IDs', () {
    final api = ApiClient(
      Dio(BaseOptions(baseUrl: 'https://localhost:7143/api/v1/')),
    );
    expect(
      api.publicAudio('a').toString(),
      'https://localhost:7143/api/v1/library/attachments/a/file',
    );
    expect(() => api.publicAudio('../secrets'), throwsFormatException);
  });
}
