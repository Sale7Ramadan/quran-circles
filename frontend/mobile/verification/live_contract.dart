// Run explicitly against the disposable local integration fixture only.
import 'dart:io';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:quran_circles/core/network/api_client.dart';
import 'package:quran_circles/features/account/repositories/account_repository.dart';
import 'package:quran_circles/features/account/services/account_api.dart';
import 'package:quran_circles/features/auth/models/account.dart';
import 'package:quran_circles/features/auth/repositories/auth_repository.dart';
import 'package:quran_circles/features/auth/services/auth_api.dart';
import 'package:quran_circles/features/library/services/library_api.dart';
import 'package:quran_circles/features/library/repositories/library_repository.dart';
import 'package:quran_circles/features/devices/services/device_api.dart';
import '../test/support/memory_store.dart';
import 'learning_checks.dart';

void main() {
  test('Android HTTPS against disposable API', () async {
    const origin = String.fromEnvironment('API_ORIGIN');
    expect(Uri.parse(origin).host, 'localhost');
    final client = ApiClient.configured();
    final library = LibraryRepository(LibraryApi(client));
    final category = (await library.categories(CancelToken())).single;
    final books = await library.contents(category.id, '', 1, CancelToken());
    expect(books.items.single.title, 'درس منشور');
    final lesson = await library.read(books.items.single.id, CancelToken());
    expect(lesson.sections.single.body, 'شرح الدرس');
    for (final (user, role, key) in [
      ('attendance.teacher', Role.teacher, 'F01_TEACHER'),
      ('attendance.student.a', Role.student, 'F01_STUDENT'),
      ('attendance.guardian', Role.guardian, 'F01_GUARDIAN'),
    ]) {
      final store = MemoryStore();
      final api = AuthApi(client);
      final auth = AuthRepository(api, store);
      final signed = await auth.login(user, Platform.environment[key]!);
      expect(signed.role, role);
      final resumed = AuthRepository(api, store);
      final profile = await resumed.restore();
      expect(profile!.sessionId, signed.sessionId);
      await checkLearning(client, resumed, role);
      final account = AccountRepository(AccountApi(client), resumed);
      final sessions = await account.sessions(CancelToken());
      expect(
        sessions.singleWhere((item) => item.current).id,
        profile.sessionId,
      );
      if (role == Role.guardian) {
        final devices = DeviceApi(client);
        await resumed.authorized(
          (access) => devices.register(access, 'integration-device-only'),
        );
        await resumed.authorized(devices.unregister);
      }
      await account.revoke(null);
      expect((await account.sessions(CancelToken())).length, 1);
      expect(await resumed.logout(all: role == Role.student), isTrue);
      expect(store.value, isNull);
    }
  });
}
