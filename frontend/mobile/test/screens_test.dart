import 'dart:convert';
import 'dart:io';
import 'dart:ui' as ui;
import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter/rendering.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:quran_circles/app.dart';
import 'package:quran_circles/core/network/api_client.dart';
import 'package:quran_circles/features/prayer_times/services/prayer_location.dart';
import 'support/memory_store.dart';

part 'support/learning_scenarios.dart';

const capture = bool.fromEnvironment('CAPTURE');
final boundary = GlobalKey();

Future<void> snapshot(WidgetTester tester, String name) async {
  if (!capture) return;
  await tester.runAsync(() async {
    final widget =
        boundary.currentContext!.findRenderObject()! as RenderRepaintBoundary;
    final image = await widget.toImage();
    final bytes = await image.toByteData(format: ui.ImageByteFormat.png);
    final dir = await Directory('build/screens').create(recursive: true);
    await File(
      '${dir.path}/$name.png',
    ).writeAsBytes(bytes!.buffer.asUint8List());
    image.dispose();
  });
}

class Fixture {
  final store = MemoryStore();
  final requests = <RequestOptions>[];
  late String role;
  Object? Function(RequestOptions)? respond;
  bool failLibrary = false;
  bool emptyLibrary = false;
  Future<void> open(
    WidgetTester tester, {
    String as = 'Teacher',
    Size size = const Size(390, 844),
  }) async {
    role = as;
    tester.view.physicalSize = size;
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);
    final dio = Dio();
    dio.interceptors.add(
      InterceptorsWrapper(
        onRequest: (options, handler) {
          requests.add(options);
          if (failLibrary && options.path == 'library/categories') {
            handler.reject(
              DioException(
                requestOptions: options,
                type: DioExceptionType.connectionTimeout,
              ),
            );
            return;
          }
          final data =
              respond?.call(options) ??
              switch (options.path) {
                'auth/login' || 'auth/refresh' => {
                  'accessToken': 'access',
                  'refreshToken': 'refresh',
                },
                'auth/me' => {
                  'userId': 'user',
                  'sessionId': 'current',
                  'userName': 'ahmad',
                  'role': role,
                },
                'teacher/circles' || 'guardian/children' => {
                  'items': [],
                  'page': 1,
                  'totalPages': 0,
                  'totalCount': 0,
                },
                'notifications/unread-count' => {'count': 0},
                'auth/sessions' => [
                  {
                    'id': 'current',
                    'isCurrent': true,
                    'platform': 'Android',
                    'deviceName': 'Android',
                    'lastUsedAt': '2026-12-20T13:00:00Z',
                  },
                  if (!requests.any((r) => r.method == 'DELETE'))
                    {
                      'id': 'other',
                      'isCurrent': false,
                      'platform': 'Web',
                      'deviceName': 'Chrome',
                      'lastUsedAt': '2026-12-19T13:00:00Z',
                    },
                ],
                'library/categories' =>
                  emptyLibrary
                      ? []
                      : [
                          {
                            'id': '1',
                            'name': 'التجويد',
                            'description': 'مخارج الحروف وصفاتها',
                          },
                          {
                            'id': '2',
                            'name': 'التفسير',
                            'description': 'تفسير سور القرآن الكريم',
                          },
                          {'id': '3', 'name': 'آداب التلاوة'},
                        ],
                _ => null,
              };
          handler.resolve(
            Response(
              requestOptions: options,
              statusCode: data == null ? 204 : 200,
              data: data,
            ),
          );
        },
      ),
    );
    await tester.pumpWidget(
      RepaintBoundary(
        key: boundary,
        child: QuranApp(client: ApiClient(dio), store: store),
      ),
    );
    await tester.pumpAndSettle();
  }

  Future<void> login(WidgetTester tester, {bool account = true}) async {
    await tester.enterText(find.byType(TextFormField).first, 'ahmad');
    await tester.enterText(find.byType(TextFormField).last, 'test');
    await tap(tester, 'تسجيل الدخول');
    if (!account) return;
    if (role != 'MosqueAdmin' && role != 'SuperAdmin') {
      await tap(tester, 'حسابي');
    }
    expect(find.text('حسابي'), findsOneWidget);
  }
}

Future<void> tap(WidgetTester tester, String title) async {
  final target = find.text(title);
  await tester.ensureVisible(target);
  await tester.pumpAndSettle();
  await tester.tap(target);
  await tester.pumpAndSettle();
}

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  setUpAll(() async {
    await (FontLoader('PlexArabic')
          ..addFont(
            rootBundle.load('assets/fonts/IBMPlexSansArabic-Regular.ttf'),
          )
          ..addFont(
            rootBundle.load('assets/fonts/IBMPlexSansArabic-SemiBold.ttf'),
          ))
        .load();
    if (capture) {
      await (FontLoader(
        'MaterialIcons',
      )..addFont(rootBundle.load('fonts/MaterialIcons-Regular.otf'))).load();
    }
  });
  learningScenarios();
  for (final size in [
    const Size(320, 568),
    const Size(390, 844),
    const Size(800, 1024),
  ]) {
    testWidgets('RTL, validation and lazy guest index at $size', (
      tester,
    ) async {
      final f = Fixture();
      await f.open(tester, size: size);
      expect(
        Directionality.of(tester.element(find.text('حلقات القرآن'))),
        TextDirection.rtl,
      );
      await snapshot(tester, 'login-${size.width.toInt()}');
      await tap(tester, 'تسجيل الدخول');
      expect(find.text('أدخل اسم المستخدم'), findsOneWidget);
      expect(f.requests, isEmpty);
      await tap(tester, 'تصفّح المكتبة كزائر');
      expect(find.text('التجويد'), findsOneWidget);
      expect(f.requests.single.headers.containsKey('Authorization'), isFalse);
      await snapshot(tester, 'guest-${size.width.toInt()}');
      await tester.tap(find.byType(BackButton));
      await tester.pumpAndSettle();
      expect(find.text('حلقات القرآن'), findsOneWidget);
    });
  }
  testWidgets('guest can open local prayer times with a 12-hour clock', (
    tester,
  ) async {
    const location = MethodChannel('quran_circles/prayer_location');
    final messenger =
        TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger;
    messenger.setMockMethodCallHandler(location, (_) async => null);
    addTearDown(() => messenger.setMockMethodCallHandler(location, null));
    final f = Fixture()
      ..respond = (request) => request.path == 'prayer-times/today'
          ? {
              'city': 'الرقة',
              'date': '2027-01-02',
              'fajr': '06:00:00',
              'sunrise': '07:35:00',
              'dhuhr': '12:28:00',
              'asr': '15:03:00',
              'maghrib': '17:21:00',
              'isha': '18:51:00',
            }
          : null;
    await f.open(tester, size: const Size(320, 660));
    await tap(tester, 'تصفّح المكتبة كزائر');
    expect(f.requests.map((r) => r.path), ['library/categories']);
    await tap(tester, 'مواقيت الصلاة');
    expect(find.text('الرقة'), findsWidgets);
    expect(find.text('الفجر'), findsOneWidget);
    final localizations = MaterialLocalizations.of(
      tester.element(find.text('الفجر')),
    );
    expect(
      find.text(
        localizations.formatTimeOfDay(const TimeOfDay(hour: 15, minute: 3)),
      ),
      findsOneWidget,
    );
    expect(find.text('15:03'), findsNothing);
    expect(f.requests.last.headers.containsKey('Authorization'), isFalse);
    await snapshot(tester, 'prayer-times-320');
  });

  testWidgets(
    'prayer location resolves on device and manual province changes the request',
    (tester) async {
      const location = MethodChannel('quran_circles/prayer_location');
      String? selected;
      final messenger =
          TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger;
      messenger.setMockMethodCallHandler(location, (call) async {
        switch (call.method) {
          case 'selected':
            return selected;
          case 'locate':
            return {'latitude': 33.51381, 'longitude': 36.27653};
          case 'select':
            selected = (call.arguments as Map)['governorate'] as String?;
            return null;
          default:
            return null;
        }
      });
      addTearDown(() => messenger.setMockMethodCallHandler(location, null));
      final boundaries = ByteData.sublistView(
        File(prayerBoundariesAsset).readAsBytesSync(),
      );
      messenger.setMockMessageHandler('flutter/assets', (key) async {
        if (const StringCodec().decodeMessage(key) == prayerBoundariesAsset) {
          return boundaries;
        }
        return messenger.delegate.send('flutter/assets', key);
      });
      addTearDown(
        () => messenger.setMockMessageHandler('flutter/assets', null),
      );
      final f = Fixture()
        ..respond = (request) {
          if (request.path != 'prayer-times/today') return null;
          return {
            'city': request.queryParameters['governorate'] == 'DI'
                ? 'دمشق'
                : 'حلب',
            'date': '2027-01-02',
            'fajr': '06:00:00',
            'sunrise': '07:35:00',
            'dhuhr': '12:28:00',
            'asr': '15:03:00',
            'maghrib': '17:21:00',
            'isha': '18:51:00',
          };
        };
      await f.open(tester, size: const Size(320, 680));
      await tap(tester, 'تصفّح المكتبة كزائر');
      expect(find.text('الجزء الرشيدي'), findsOneWidget);
      await tap(tester, 'مواقيت الصلاة');
      expect(f.requests.last.queryParameters, {'governorate': 'DI'});
      expect(find.textContaining('AlAdhan'), findsNothing);

      await tester.tap(find.byType(DropdownButtonFormField<String>));
      await tester.pumpAndSettle();
      await tap(tester, 'حلب');
      expect(f.requests.last.queryParameters, {'governorate': 'HL'});
      expect(selected, 'HL');
      await snapshot(tester, 'prayer-governorate-320');
    },
  );

  testWidgets('guest retries a failed category request', (tester) async {
    final f = Fixture()..failLibrary = true;
    await f.open(tester);
    await tap(tester, 'تصفّح المكتبة كزائر');
    f.failLibrary = false;
    await tap(tester, 'إعادة المحاولة');
    expect(find.text('التجويد'), findsOneWidget);
  });
  testWidgets('guardian sessions, revoke and logout', (tester) async {
    final f = Fixture();
    await f.open(tester, as: 'Guardian');
    await f.login(tester);
    expect(find.text('إشعارات الجهاز'), findsOneWidget);
    await snapshot(tester, 'account');
    expect(f.requests.take(2).map((e) => e.path), ['auth/login', 'auth/me']);
    await tap(tester, 'الأجهزة المسجّل دخولها');
    await snapshot(tester, 'sessions');
    await tap(tester, 'تسجيل الخروج');
    await tap(tester, 'تأكيد');
    expect(find.text('Chrome'), findsNothing);
    expect(
      f.requests.where((r) => r.method == 'DELETE').single.path,
      'auth/sessions/other',
    );
    await tester.tap(find.byType(BackButton));
    await tester.pumpAndSettle();
    await tap(tester, 'تسجيل الخروج');
    await tap(tester, 'تأكيد');
    expect(f.store.value, isNull);
    expect(find.text('حلقات القرآن'), findsOneWidget);
  });
  testWidgets(
    'password confirmation and mandatory login after successful change',
    (tester) async {
      final f = Fixture();
      await f.open(tester);
      await f.login(tester);
      await tap(tester, 'تغيير كلمة المرور');
      await snapshot(tester, 'password');
      final fields = find.byType(TextFormField);
      for (final (i, v) in ['old', 'مدرسة١', 'different'].indexed) {
        await tester.enterText(fields.at(i), v);
      }
      await tap(tester, 'حفظ كلمة المرور');
      expect(find.text('أدخل كلمة مرور من 8 إلى 128 محرفاً.'), findsOneWidget);
      expect(find.text('كلمتا المرور غير متطابقتين.'), findsOneWidget);
      await tester.enterText(fields.at(1), 'مدرستي١٢');
      await tester.enterText(fields.last, 'مدرستي١٢');
      await tap(tester, 'حفظ كلمة المرور');
      expect(f.store.value, isNull);
      expect(find.text('حلقات القرآن'), findsOneWidget);
      expect(f.requests.last.path, 'auth/change-password');
    },
  );
  testWidgets('small screen with enlarged text and empty index', (
    tester,
  ) async {
    tester.platformDispatcher.textScaleFactorTestValue = 1.6;
    addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
    final f = Fixture()..emptyLibrary = true;
    await f.open(tester, size: const Size(320, 568));
    await tap(tester, 'تصفّح المكتبة كزائر');
    expect(find.text('لا توجد تصنيفات منشورة حالياً.'), findsOneWidget);
  });
  testWidgets('admin sees web guidance only, no extra data fetch', (
    tester,
  ) async {
    final f = Fixture();
    await f.open(tester, as: 'MosqueAdmin');
    await f.login(tester);
    expect(find.text('الأجهزة المسجّل دخولها'), findsNothing);
    expect(find.textContaining('لوحة الإدارة على الموقع'), findsOneWidget);
    expect(f.requests.length, 2);
  });
}
