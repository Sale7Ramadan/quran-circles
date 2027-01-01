part of '../screens_test.dart';

Map<String, dynamic> _page(List items) => {
  'items': items,
  'page': 1,
  'totalPages': 1,
  'totalCount': items.length,
};
Object? _study(RequestOptions request) {
  const circle = {
    'circleId': 'c',
    'circleName': 'حلقة الفجر',
    'mosqueName': 'جامع النور',
    'mosqueId': 'm',
    'assignmentId': 'a',
    'isCircleActive': true,
    'isMosqueActive': true,
  };
  const child = {
    'id': 's',
    'studentId': 's',
    'fullName': 'عمر خالد',
    'educationLevelName': 'الصف الخامس',
    'isAccountActive': true,
    'enrollmentId': 'e',
    ...circle,
  };
  const summary = {
    'recitations': {'uniquePages': 16, 'recordCount': 8},
    'revisions': {'uniquePages': 9, 'recordCount': 3},
    'homeworks': {'recordCount': 2},
  };
  const notification = {
    'id': 'n',
    'body': 'تم تسجيل المراجعة.',
    'title': 'مراجعة جديدة',
    'createdAt': '2026-11-01T08:00:00Z',
  };
  const lesson = {
    'id': 'l',
    'title': 'أحكام النون الساكنة',
    'description': 'الإظهار والإدغام',
  };
  return switch (request.path) {
    'teacher/circles' => _page([
      circle,
      {...circle, 'circleName': 'حلقة العصر', 'circleId': 'b'},
    ]),
    'teacher/circles/c/students' => _page([child]),
    'mosques/m/reports/students' => {
      ..._page([
        {
          'id': 's',
          'cells': ['عمر خالد', 4, 1],
        },
      ]),
      'mosque': 'جامع النور',
      'title': 'الطلاب',
      'columns': ['الطالب', 'حضور', 'غياب'],
      'metrics': [],
      'from': '2026-11-01',
      'to': '2026-11-15',
    },
    'student/profile' => child,
    'student/circle' => {'enrollment': circle, 'teacherName': 'أحمد'},
    'guardian/children' => _page([child]),
    'notifications/unread-count' => {'count': 1},
    'notifications' => _page([notification]),
    'notifications/n' || 'notifications/n/read' => notification,
    'mosques/m/circles/c/attendance' => {
      'canWrite': true,
      'students': _page([
        for (final name in ['عمر خالد', 'آدم علي'])
          {'studentId': name, 'studentName': name, 'canWrite': true},
      ]),
    },
    'student/summary' ||
    'guardian/children/s/summary' ||
    'mosques/m/students/s/summary' => summary,
    'student/recitations' ||
    'guardian/children/s/recitations' ||
    'mosques/m/students/s/recitations' => _page([]),
    'library/categories/1/contents' => _page([lesson]),
    'library/contents/l' => lesson,
    'library/contents/l/sections' => [
      {
        'title': 'الإظهار الحلقي',
        'body':
            'تُظهر النون الساكنة والتنوين إذا جاء بعدهما حرف من حروف الحلق.',
        'attachments': [
          {'id': 'audio', 'fileType': 2},
        ],
      },
    ],
    _ => null,
  };
}

void learningScenarios() {
  testWidgets('circle report opens read-only history on tablet', (
    tester,
  ) async {
    final f = Fixture()..respond = _study;
    await f.open(tester, size: const Size(800, 1024));
    await f.login(tester, account: false);
    await tap(tester, 'حلقة الفجر');
    await tap(tester, 'التقارير');
    expect(f.requests.last.queryParameters['circleId'], 'c');
    await snapshot(tester, 'report');
    await tap(tester, 'عرض السجل للقراءة');
    await tap(tester, 'التسميع');
    expect(find.text('إضافة'), findsNothing);
  });
  testWidgets('teacher discards unsaved attendance only after confirmation', (
    tester,
  ) async {
    final f = Fixture()..respond = _study;
    await f.open(tester, size: const Size(320, 568));
    await f.login(tester, account: false);
    await tap(tester, 'حلقة الفجر');
    await tap(tester, 'الحضور');
    await tester.tap(find.text('بعذر').first);
    await tester.pumpAndSettle();
    await tester.tap(find.byType(BackButton));
    await tester.pumpAndSettle();
    await tap(tester, 'إلغاء');
    expect(find.text('حفظ التغييرات (1)'), findsOneWidget);
    await tester.tap(find.byType(BackButton));
    await tester.pumpAndSettle();
    await tap(tester, 'تأكيد');
    expect(find.text('الحضور'), findsOneWidget);
    expect(f.requests.any((r) => r.method == 'PATCH'), isFalse);
  });
  testWidgets('teacher opens roster and saves only the marked student', (
    tester,
  ) async {
    final f = Fixture()..respond = _study;
    await f.open(tester);
    await f.login(tester, account: false);
    await snapshot(tester, 'teacher');
    expect(f.requests.last.path, 'teacher/circles');
    await tap(tester, 'حلقة الفجر');
    await snapshot(tester, 'roster');
    await tap(tester, 'الحضور');
    await tester.tap(find.text('حاضر').first);
    await tester.pumpAndSettle();
    await snapshot(tester, 'attendance');
    await tap(tester, 'حفظ التغييرات (1)');
    final patch = f.requests.singleWhere((r) => r.method == 'PATCH');
    expect(patch.data['students'], [
      {'studentId': 'عمر خالد', 'status': 1},
    ]);
    await tester.tap(find.byType(BackButton));
    await tester.pumpAndSettle();
    await tap(tester, 'عمر خالد');
    await tap(tester, 'التسميع');
    await tap(tester, 'إضافة');
    await snapshot(tester, 'editor');
    await tap(tester, 'حفظ');
    expect(find.textContaining('اختر جزءاً'), findsOneWidget);
    for (final (i, value) in ['1', '1', '2'].indexed) {
      await tester.enterText(find.byType(TextFormField).at(i), value);
    }
    await tap(tester, 'حفظ');
    expect(
      f.requests.where((r) => r.method == 'POST').last.path,
      'mosques/m/students/s/recitations',
    );
  });
  for (final role in ['Guardian', 'Student']) {
    testWidgets('$role sees an authorized read-only record list', (
      tester,
    ) async {
      final f = Fixture()..respond = _study;
      await f.open(tester, as: role, size: const Size(320, 568));
      await f.login(tester, account: false);
      if (role == 'Guardian') await tap(tester, 'عمر خالد');
      await snapshot(tester, role);
      await tap(tester, 'التسميع');
      expect(find.text('إضافة'), findsNothing);
      expect(
        f.requests.last.path,
        role == 'Guardian'
            ? 'guardian/children/s/recitations'
            : 'student/recitations',
      );
    });
  }
  testWidgets('inbox reads the notification after details are open', (
    tester,
  ) async {
    final f = Fixture()..respond = _study;
    await f.open(tester, as: 'Guardian');
    await f.login(tester, account: false);
    await tester.tap(find.byTooltip('الإشعارات'));
    await tester.pumpAndSettle();
    await snapshot(tester, 'inbox');
    expect(f.requests.any((r) => r.method == 'PATCH'), isFalse);
    await tap(tester, 'مراجعة جديدة');
    expect(find.text('تم تسجيل المراجعة.'), findsOneWidget);
    final paths = f.requests.map((r) => r.path).toList();
    expect(
      paths.indexOf('notifications/n'),
      lessThan(paths.indexOf('notifications/n/read')),
    );
    expect(paths.last, 'notifications');
  });
  testWidgets('guest reads a published lesson without a session or autoplay', (
    tester,
  ) async {
    final f = Fixture()..respond = _study;
    await f.open(tester);
    await tap(tester, 'تصفّح المكتبة كزائر');
    await tap(tester, 'التجويد');
    await tap(tester, 'أحكام النون الساكنة');
    expect(find.text('الإظهار الحلقي'), findsOneWidget);
    expect(find.text('تشغيل المقطع'), findsOneWidget);
    expect(
      f.requests.every(
        (r) =>
            !r.headers.containsKey('Authorization') &&
            r.path.startsWith('library/'),
      ),
      isTrue,
    );
    await snapshot(tester, 'lesson');
  });
}
