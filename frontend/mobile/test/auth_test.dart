import 'dart:async';
import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:quran_circles/core/network/api_client.dart';
import 'package:quran_circles/features/auth/models/account.dart';
import 'package:quran_circles/features/auth/services/auth_api.dart';
import 'package:quran_circles/features/auth/repositories/auth_repository.dart';
import 'package:quran_circles/features/devices/repositories/device_repository.dart';
import 'package:quran_circles/features/devices/services/messaging_service.dart';
import 'package:quran_circles/features/devices/services/device_api.dart';
import 'support/memory_store.dart';

class _Api extends AuthApi {
  _Api() : super(ApiClient(Dio()));
  final pending = Completer<Tokens>();
  int renewals = 0;
  @override
  Future<Tokens> login(String name, String password) async =>
      const Tokens('old', 'first');
  @override
  Future<Account> me(String access) async =>
      const Account('u', 's', 'user', Role.guardian);
  @override
  Future<Tokens> refresh(String token) {
    renewals++;
    return pending.future;
  }

  @override
  Future<void> logout(String access, {bool all = false}) async {}
}

class _Messenger implements MessagingService {
  final events = StreamController<String>.broadcast();
  @override
  Future<bool> allowed({required bool ask}) async => true;
  @override
  Stream<String> get registrations => events.stream;
  @override
  Future<void> register() async {}
  @override
  Future<void> unregister() async {}
}

void main() {
  late _Api api;
  late MemoryStore store;
  late AuthRepository auth;
  const expired = ApiFailure('expired', status: 401);
  const fresh = Tokens('new', 'second');
  setUp(() async {
    api = _Api();
    store = MemoryStore();
    auth = AuthRepository(api, store);
    await auth.login('user', 'test');
  });
  test('concurrent and late 401 share rotation, read retries once', () async {
    final delayed = Completer<String>();
    Future<String> read(String token) async =>
        token == 'old' ? throw expired : token;
    final lateRead = auth.authorized(
      (token) async => token == 'old' ? delayed.future : token,
      retryRead: true,
    );
    final reads = List.generate(
      3,
      (_) => auth.authorized(read, retryRead: true),
    );
    api.pending.complete(fresh);
    expect(await Future.wait(reads), everyElement('new'));
    delayed.completeError(expired);
    expect(await lateRead, 'new');
    expect(api.renewals, 1);
    expect(store.value, 'second');
  });
  test('a write is never replayed', () async {
    int attempts = 0;
    api.pending.complete(fresh);
    await expectLater(
      auth.authorized<void>((_) async {
        attempts++;
        throw expired;
      }),
      throwsA(isA<ApiFailure>()),
    );
    expect(attempts, 1);
    expect(api.renewals, 1);
  });
  test('wrong scope never refreshes', () async {
    await expectLater(
      auth.authorized<void>(
        (_) async => throw const ApiFailure('forbidden', status: 403),
      ),
      throwsA(isA<ApiFailure>()),
    );
    expect(api.renewals, 0);
    expect(store.value, 'first');
  });
  test('logout during rotation cannot restore a previous user', () async {
    final result = auth.authorized<void>(
      (_) async => throw expired,
      retryRead: true,
    );
    final assertion = expectLater(result, throwsA(isA<ApiFailure>()));
    await Future<void>.delayed(Duration.zero);
    expect(api.renewals, 1);
    await auth.logout();
    api.pending.complete(fresh);
    await assertion;
    expect(store.value, isNull);
    expect(auth.active, isFalse);
  });
  test('offline before sending retains the stored refresh token', () async {
    final attempt = auth.restore();
    await attempt;
    final result = auth.authorized<void>((_) async => throw expired);
    final assertion = expectLater(result, throwsA(isA<ApiFailure>()));
    await Future<void>.delayed(Duration.zero);
    api.pending.completeError(const ApiFailure('offline', notSent: true));
    await assertion;
    expect(store.value, 'first');
  });
  test('unconfirmed rotation cannot replay old credentials', () async {
    final result = auth.authorized<void>((_) async => throw expired);
    final assertion = expectLater(result, throwsA(isA<ApiFailure>()));
    await Future<void>.delayed(Duration.zero);
    api.pending.completeError(const ApiFailure('lost response'));
    await assertion;
    expect(store.value, isNull);
    expect(await auth.restore(), isNull);
  });
  test(
    'device registration uses session and ignores callbacks after stop',
    () async {
      final messenger = _Messenger();
      final dio = Dio();
      final requests = <RequestOptions>[];
      dio.interceptors.add(
        InterceptorsWrapper(
          onRequest: (options, handler) {
            requests.add(options);
            handler.resolve(Response(requestOptions: options, statusCode: 204));
          },
        ),
      );
      final devices = DeviceRepository(
        auth,
        DeviceApi(ApiClient(dio)),
        messenger,
      )..sync();
      await Future<void>.delayed(Duration.zero);
      final ready = Completer<void>();
      devices.state.addListener(() {
        if (!ready.isCompleted && devices.state.value == Registration.active) {
          ready.complete();
        }
      });
      messenger.events.add('first');
      await ready.future.timeout(const Duration(seconds: 2));
      expect(devices.state.value, Registration.active);
      devices.stop();
      messenger.events.add('late');
      await messenger.events.close();
      expect(requests.single.path, 'devices/current');
      expect(requests.single.headers['Authorization'], 'Bearer old');
      expect(requests.single.data, {'fid': 'first'});
    },
  );
}
