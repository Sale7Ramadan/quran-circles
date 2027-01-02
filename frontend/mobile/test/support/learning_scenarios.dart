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
    'student/recitations' || 'mosques/m/students/s/recitations' => _page([]),
    'guardian/children/s/recitations' => _page([
      {
        'id': 'r',
        'juzNumber': 1,
        'fromPage': 3,
        'toPage': 5,
        'rating': 4,
        'recitationAt': '2026-12-01T12:00:00Z',
      },
    ]),
    'guardian/children/s/recitations/r' => {
      'id': 'r',
      'juzNumber': 1,
      'fromPage': 3,
      'toPage': 5,
      'rating': 4,
      'recitationAt': '2026-12-01T12:00:00Z',
      'notes': 'راجع مطلع السورة',
    },
    'guardian/children/s/homeworks/h' => {
      'id': 'h',
      'juzNumber': 1,
      'fromPage': 6,
      'toPage': 7,
      'dueDate': '2026-12-04',
      'createdAt': '2026-12-01T10:00:00Z',
      'description': 'حضّر الصفحتين للتسميع',
    },
    'guardian/children/s/homeworks' => _page([
      {
        'id': 'h',
        'juzNumber': 1,
        'fromPage': 6,
        'toPage': 7,
        'dueDate': '2026-12-04',
        'createdAt': '2026-12-01T10:00:00Z',
      },
    ]),
    'guardian/children/s/attendance' => _page([
      if (request.queryParameters['status'] == 2)
        {'status': 2, 'date': '2026-12-02'}
      else
        {'status': 3, 'date': '2026-12-03'},
    ]),
    'library/categories/1/contents' => _page([lesson]),
    'library/contents/l' => lesson,
    'library/attachments/image/file' => base64Decode(
      'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jX1sAAAAASUVORK5CYII=',
    ),
    'library/contents/l/sections' => [
      {
        'title': 'الإظهار الحلقي',
        'body':
            'تُظهر النون الساكنة والتنوين إذا جاء بعدهما حرف من حروف الحلق.',
        'attachments': [
          {'id': 'image', 'fileType': 'image'},
          {'id': 'audio', 'fileType': 'audio'},
        ],
      },
    ],
    _ => null,
  };
}

void learningScenarios() {
  testWidgets('teacher loads the authorized mosque logo in the home header', (
    tester,
  ) async {
    final f = Fixture()
      ..respond = (request) => request.path == 'mosques/m/logo'
          ? base64Decode(
              'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jX1sAAAAASUVORK5CYII=',
            )
          : _study(request);
    await f.open(tester);
    await f.login(tester, account: false);
    expect(find.bySemanticsLabel('شعار الجامع'), findsOneWidget);
    final request = f.requests.singleWhere((r) => r.path == 'mosques/m/logo');
    expect(request.headers['Authorization'], 'Bearer access');
    expect(request.responseType, ResponseType.bytes);
  });

  testWidgets('teacher sees the default symbol when a mosque has no logo', (
    tester,
  ) async {
    final f = Fixture()..respond = _study;
    await f.open(tester);
    await f.login(tester, account: false);
    expect(find.bySemanticsLabel('شعار الجامع'), findsNothing);
    expect(find.byIcon(Icons.auto_stories_outlined), findsOneWidget);
  });

  testWidgets('teacher sees clear add actions and whole-number exam results', (
    tester,
  ) async {
    const route = 'mosques/m/students/s/examinations';
    const passed = {
      'id': 'passed',
      'title': 'اختبار الحفظ',
      'examinationAt': '2026-12-01T12:00:00Z',
      'percentage': 92.5,
      'result': 1,
    };
    final failed = {
      ...passed,
      'id': 'failed',
      'title': 'اختبار التجويد',
      'percentage': 30.25,
      'result': 2,
    };
    final f = Fixture()
      ..respond = (request) => switch (request.path) {
        'mosques/m/students/s/revisions' ||
        'mosques/m/students/s/homeworks' => _page([]),
        route => _page([passed, failed]),
        '$route/passed' => {
          ...passed,
          'questions': [
            {'questionNumber': 1, 'obtainedScore': 9.25, 'maxScore': 10.0},
            {'questionNumber': 2},
          ],
        },
        _ => _study(request),
      };
    await f.open(tester, size: const Size(390, 844));
    await f.login(tester, account: false);
    await tap(tester, 'حلقة الفجر');
    await tap(tester, 'عمر خالد');

    final add = find.widgetWithText(FilledButton, 'إضافة');
    for (final section in ['التسميع', 'المراجعة', 'الواجبات']) {
      await tap(tester, section);
      expect(add, findsOneWidget);
      expect(tester.getSize(add).width, greaterThan(300));
      await tester.tap(find.byType(BackButton));
      await tester.pumpAndSettle();
    }

    await tap(tester, 'الاختبارات');
    expect(add, findsOneWidget);
    final colors = Theme.of(tester.element(add)).colorScheme;
    expect(tester.widget<Text>(find.text('ناجح')).style!.color, colors.primary);
    expect(tester.widget<Text>(find.text('راسب')).style!.color, colors.error);
    expect(find.textContaining('93%'), findsOneWidget);
    expect(find.textContaining('30%'), findsOneWidget);
    await snapshot(tester, 'teacher-exams');

    await tap(tester, 'اختبار الحفظ');
    expect(find.text('9 من 10'), findsOneWidget);
    expect(find.text('سؤال 2'), findsOneWidget);
    final result = find.text('ناجح');
    expect(
      tester.getTopLeft(result).dy,
      greaterThan(tester.getBottomLeft(find.text('سؤال 2')).dy),
    );
    expect(find.text('العلامة 93%'), findsOneWidget);
    await snapshot(tester, 'teacher-exam-details');
    await tester.tap(find.byType(BackButton));
    await tester.pumpAndSettle();

    await tap(tester, 'إضافة');
    expect(find.text('نص السؤال (اختياري)'), findsOneWidget);
    final resultField = find.byType(DropdownButtonFormField<int>);
    expect(
      tester.getTopLeft(resultField).dy,
      greaterThan(tester.getBottomLeft(find.text('المحصلة *')).dy),
    );
    final maximum = find.widgetWithText(TextFormField, 'الدرجة العظمى *');
    final earned = find.widgetWithText(TextFormField, 'المحصلة *');
    final maximumInput = find.descendant(
      of: maximum,
      matching: find.byType(EditableText),
    );
    final numberController = tester
        .widget<EditableText>(maximumInput)
        .controller;
    await tester.enterText(maximum, '125');
    await tester.ensureVisible(maximum);
    await tester.pumpAndSettle();
    for (final fraction in [0.15, 0.5, 0.85]) {
      final box = tester.getRect(maximum);
      await tester.tapAt(
        Offset(box.left + box.width * fraction, box.center.dy),
      );
      await tester.pumpAndSettle();
      expect(
        numberController.selection,
        const TextSelection(baseOffset: 0, extentOffset: 3),
      );
    }
    await tester.sendKeyEvent(LogicalKeyboardKey.backspace);
    await tester.pumpAndSettle();
    expect(numberController.text, isEmpty);
    await tester.enterText(maximum, '٢٠');
    await tester.enterText(earned, '٢١');
    await tester.pumpAndSettle();
    expect(find.text('المحصّلة أكبر من الدرجة العظمى.'), findsOneWidget);
    expect(find.text('أكمل درجات الأسئلة لعرض النسبة.'), findsOneWidget);
    expect(
      f.requests.any(
        (r) => r.method == 'POST' && r.path.endsWith('/examinations'),
      ),
      isFalse,
    );
    await snapshot(tester, 'teacher-exam-score-error');
    await tester.enterText(earned, '١٧');
    await tester.pumpAndSettle();
    expect(find.text('17 من 20'), findsOneWidget);
    expect(find.text('85%'), findsOneWidget);
    expect(find.text('المحصّلة أكبر من الدرجة العظمى.'), findsNothing);
    await tester.ensureVisible(find.text('العلامة قبل الحفظ'));
    await tester.pumpAndSettle();
    await snapshot(tester, 'teacher-exam-editor');
  });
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
    await tap(tester, 'حضور اليوم');
    await tester.tap(find.text('بعذر').first);
    await tester.pumpAndSettle();
    await tester.tap(find.byType(BackButton));
    await tester.pumpAndSettle();
    await tap(tester, 'إلغاء');
    expect(find.text('حفظ الحضور'), findsOneWidget);
    await snapshot(tester, 'teacher-attendance-320');
    await tester.tap(find.byType(BackButton));
    await tester.pumpAndSettle();
    await tap(tester, 'تأكيد');
    expect(find.text('حضور اليوم'), findsOneWidget);
    expect(f.requests.any((r) => r.method == 'PATCH'), isFalse);
  });
  testWidgets(
    'teacher saves default attendance and returns to the same roster',
    (tester) async {
      final f = Fixture();
      final savedStatus = <String, int>{};
      f.respond = (request) {
        if (request.path == 'mosques/m/circles/c/attendance') {
          if (request.method == 'PATCH') {
            for (final change in request.data['students'] as List) {
              savedStatus[change['studentId']] = change['status'];
            }
          }
          return {
            'canWrite': true,
            'students': _page([
              for (final name in ['عمر خالد', 'آدم علي'])
                {
                  'studentId': name,
                  'studentName': name,
                  'canWrite': true,
                  'status': savedStatus[name],
                },
            ]),
          };
        }
        return _study(request);
      };
      await f.open(tester);
      await f.login(tester, account: false);
      await snapshot(tester, 'teacher');
      expect(f.requests.any((r) => r.path == 'teacher/circles'), isTrue);
      await tap(tester, 'حلقة الفجر');
      await snapshot(tester, 'roster');
      await tester.enterText(find.byType(TextField), 'عمر');
      await tester.pumpAndSettle();
      await tap(tester, 'حضور اليوم');
      expect(f.requests.last.queryParameters['date'], isNotEmpty);
      expect(find.text('2 حاضر'), findsOneWidget);
      expect(f.requests.any((r) => r.method == 'PATCH'), isFalse);
      await tester.tap(find.widgetWithText(ChoiceChip, 'غائب').first);
      await tester.pumpAndSettle();
      expect(find.text('1 غائب'), findsOneWidget);
      await snapshot(tester, 'teacher-attendance-390');
      await tap(tester, 'حفظ الحضور');
      final patch = f.requests.singleWhere((r) => r.method == 'PATCH');
      expect(patch.data['students'], [
        {'studentId': 'عمر خالد', 'status': 2},
        {'studentId': 'آدم علي', 'status': 1},
      ]);
      expect(find.text('تم حفظ الحضور'), findsOneWidget);
      await tap(tester, 'العودة إلى طلاب الحلقة');
      expect(
        tester.widget<EditableText>(find.byType(EditableText)).controller.text,
        'عمر',
      );
      await tap(tester, 'عمر خالد');
      await tap(tester, 'التسميع');
      await tap(tester, 'إضافة');
      await snapshot(tester, 'editor');
      expect(find.text('نص الحفظ'), findsNothing);
      expect(find.text('نص التسميع'), findsNothing);
      await tester.tap(find.textContaining('اليوم').first);
      await tester.pumpAndSettle();
      expect(find.byType(DatePickerDialog), findsOneWidget);
      final confirmDate = MaterialLocalizations.of(
        tester.element(find.byType(DatePickerDialog)),
      ).okButtonLabel;
      await tap(tester, confirmDate);
      expect(find.byType(TimePickerDialog), findsNothing);
      await tap(tester, 'حفظ');
      expect(find.textContaining('اختر جزءاً'), findsOneWidget);
      for (final (i, value) in ['١', '۱', '٢'].indexed) {
        await tester.enterText(find.byType(TextFormField).at(i), value);
      }
      await tap(tester, 'حفظ');
      expect(find.textContaining('اختر تقييم التسميع'), findsOneWidget);
      await tap(tester, 'بحاجة لإعادة');
      expect(find.textContaining('تُحسب الصفحات عند إعادة'), findsOneWidget);
      await tap(tester, 'جيد جداً');
      await tap(tester, 'حفظ');
      expect(
        f.requests.where((r) => r.method == 'POST').last.data['rating'],
        2,
      );
      expect(
        f.requests.where((r) => r.method == 'POST').last.path,
        'mosques/m/students/s/recitations',
      );
      await tester.tap(find.byTooltip('العودة إلى طلاب الحلقة'));
      await tester.pumpAndSettle();
      expect(find.text('حلقة الفجر'), findsOneWidget);
      expect(
        tester.widget<EditableText>(find.byType(EditableText)).controller.text,
        'عمر',
      );
    },
  );
  testWidgets('teacher reuses the latest range from the current enrollment', (
    tester,
  ) async {
    const path = 'mosques/m/students/s/recitations';
    var recent = <String, dynamic>{
      'id': 'recent',
      'juzNumber': 1,
      'fromPage': 3,
      'toPage': 5,
      'rating': 4,
      'notes': 'الملاحظة القديمة',
      'recitationAt': '2026-12-01T12:00:00Z',
    };
    final f = Fixture();
    f.respond = (request) {
      if (request.path != path) return _study(request);
      if (request.method == 'POST') {
        recent = {
          ...recent,
          ...Map<String, dynamic>.from(request.data as Map),
          'id': 'new',
          'recitationAt': DateTime.now().toUtc().toIso8601String(),
        };
        return recent;
      }
      return _page([recent]);
    };
    await f.open(tester);
    await f.login(tester, account: false);
    await tap(tester, 'حلقة الفجر');
    await tap(tester, 'عمر خالد');
    expect(
      find.textContaining('بحاجة لإعادة · من صفحة 3 إلى صفحة 5'),
      findsOneWidget,
    );
    final previewRead = f.requests.singleWhere((r) => r.path == path);
    expect(previewRead.queryParameters['enrollmentId'], 'e');
    expect(previewRead.queryParameters['pageSize'], 1);
    await snapshot(tester, 'teacher-student-latest');

    await tap(tester, 'التسميع');
    await tap(tester, 'إضافة');
    await tap(tester, 'استخدم آخر نطاق صفحات');
    final fields = find.byType(EditableText);
    expect(tester.widget<EditableText>(fields.at(0)).controller.text, '1');
    expect(tester.widget<EditableText>(fields.at(1)).controller.text, '3');
    expect(tester.widget<EditableText>(fields.at(2)).controller.text, '5');
    expect(find.text('الملاحظة القديمة'), findsNothing);
    await snapshot(tester, 'teacher-recitation-reuse');
    await tap(tester, 'حفظ');
    expect(find.textContaining('اختر تقييم التسميع'), findsOneWidget);
    await tap(tester, 'جيد');
    await tap(tester, 'حفظ');
    final write = f.requests.singleWhere(
      (r) => r.path == path && r.method == 'POST',
    );
    expect(write.data['fromPage'], 3);
    expect(write.data['toPage'], 5);
    expect(write.data['rating'], 3);
    expect(write.data['notes'], isNull);
    expect(find.text('آخر سجل أضفته'), findsOneWidget);
    expect(find.text('إضافة'), findsOneWidget);
    await tester.tap(find.byType(BackButton));
    await tester.pumpAndSettle();
    expect(find.textContaining('جيد · من صفحة 3 إلى صفحة 5'), findsOneWidget);
  });
  for (final width in [320, 390, 800]) {
    testWidgets('family quick links on $width with accessible text', (
      tester,
    ) async {
      if (width == 320) {
        tester.platformDispatcher.textScaleFactorTestValue = 1.6;
        addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      }
      final f = Fixture()..respond = _study;
      await f.open(
        tester,
        as: 'Guardian',
        size: Size(width.toDouble(), width == 800 ? 1024 : 844),
      );
      await f.login(tester, account: false);
      await tap(tester, 'عمر خالد');
      await snapshot(tester, 'family-$width');
      if (width == 390) {
        await tap(tester, 'آخر تسميع');
        expect(find.text('راجع مطلع السورة'), findsOneWidget);
        expect(f.requests.last.path, 'guardian/children/s/recitations/r');
        await tester.tap(find.byType(BackButton));
        await tester.pumpAndSettle();
        await tap(tester, 'واجب');
        expect(find.text('حضّر الصفحتين للتسميع'), findsOneWidget);
        expect(f.requests.last.path, 'guardian/children/s/homeworks/h');
        await tester.tap(find.byType(BackButton));
        await tester.pumpAndSettle();
      }
      await tap(tester, 'آخر غياب');
      expect(find.text('بعذر'), findsOneWidget);
      expect(find.text('تعديل أو حذف'), findsNothing);
    });
  }
  for (final role in ['Guardian', 'Student']) {
    testWidgets('$role sees an authorized read-only record list', (
      tester,
    ) async {
      final f = Fixture()..respond = _study;
      await f.open(tester, as: role, size: const Size(320, 568));
      await f.login(tester, account: false);
      if (role == 'Guardian') await tap(tester, 'عمر خالد');
      if (role == 'Guardian') {
        expect(find.text('بحاجة لإعادة'), findsOneWidget);
        expect(
          find.textContaining('موعد التسليم 4 كانون الأول 2026'),
          findsOneWidget,
        );
        expect(
          find.textContaining('غياب بعذر · 3 كانون الأول 2026'),
          findsOneWidget,
        );
      }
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
  testWidgets('teacher submits today and returns to a saved receipt', (
    tester,
  ) async {
    const path = 'mosques/m/circles/c/teacher-attendance/today';
    String? sent;
    final fixture = Fixture()
      ..respond = (request) {
        if (request.path != path) return _study(request);
        if (request.method == 'POST') {
          final data = request.data as Map;
          expect(data['date'], '2027-01-02');
          sent = data['lessonTopic'] as String;
        }
        return {
          'date': '2027-01-02',
          'canSubmit': sent == null,
          'lessonTopic': sent,
          'submittedAt': sent == null ? null : '2027-01-02T09:00:00Z',
        };
      };

    await fixture.open(tester, size: const Size(320, 660));
    await fixture.login(tester, account: false);
    await tap(tester, 'حلقة الفجر');
    await tap(tester, 'سجّل حضوري');
    await tester.enterText(find.byType(TextField), '  مخارج الحروف  ');
    await tap(tester, 'إرسال الحضور');
    expect(sent, 'مخارج الحروف');
    expect(
      find.text('تم تسجيل حضورك وإرسال موضوع الدرس للإدارة.'),
      findsOneWidget,
    );
    await snapshot(tester, 'teacher-check-in');
    await tester.tap(find.byType(BackButton));
    await tester.pumpAndSettle();
    await tap(tester, 'سجّل حضوري');
    expect(find.text('إرسال الحضور'), findsNothing);
    expect(
      fixture.requests.where((r) => r.path == path && r.method == 'POST'),
      hasLength(1),
    );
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
    final enlarge = find.descendant(
      of: find.byTooltip('تكبير الصورة'),
      matching: find.byType(InkWell),
    );
    await tester.ensureVisible(enlarge);
    await tester.tap(enlarge);
    await tester.pumpAndSettle();
    expect(find.byType(InteractiveViewer), findsOneWidget);
    expect(find.text('صورة الدرس'), findsOneWidget);
  });
}
