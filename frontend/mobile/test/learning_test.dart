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

class _LostReply extends Fake implements RecordsRepository {
  int calls = 0;
  @override
  Future<void> save(StudyRecord? record, Json data) async {
    calls++;
    throw const ApiFailure('timeout');
  }
}

void main() {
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
  test('partial attendance preserves versions, untouched and locked rows', () {
    final board = Board.from({
      'canWrite': true,
      'students': {
        'page': 1,
        'totalPages': 1,
        'totalCount': 3,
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
            'studentId': 'c',
            'studentName': 'C',
            'isClosed': true,
            'canWrite': false,
          },
        ],
      },
    });
    board.rows.items.first.notes = '';
    board.rows.items.last.status = 2;
    expect(board.changes, [
      {'studentId': 'a', 'version': 5, 'status': 1, 'notes': null},
    ]);
  });
  test('exam requires unique positive numbers and paired scores', () {
    final vm = EditorModel(_LostReply(), RecordKind.exam, null)..result = 1;
    vm.fields['title'] = 'اختبار';
    final q = vm.questions.first;
    q.max = '10';
    expect(vm.payload, throwsFormatException);
    q.score = '11';
    expect(vm.payload, throwsFormatException);
    q.score = '9.25';
    vm.addQuestion();
    vm.questions.last.number = '1';
    expect(vm.payload, throwsFormatException);
    vm.questions.last.number = '2';
    expect(vm.payload()['questions'][0]['obtainedScore'], 9.25);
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
