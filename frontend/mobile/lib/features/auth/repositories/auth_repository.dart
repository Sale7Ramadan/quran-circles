import '../../../core/network/api_client.dart';
import '../../../core/storage/session_store.dart';
import '../models/account.dart';
import '../services/auth_api.dart';

/// Owns the native session. The refresh credential never reaches a view model.
class AuthRepository {
  AuthRepository(this._api, this._store);
  final AuthApi _api;
  final SessionStore _store;
  String? _access;
  int _epoch = 0;
  Future<String>? _refreshing;
  Future<void> _storageQueue = Future.value();
  void Function(String message)? onExpired;
  int get epoch => _epoch;
  bool get active => _access != null;

  void _check(int expected) {
    if (_epoch != expected) {
      throw const ApiFailure('تغيّر تسجيل الدخول. حاول مجدداً.');
    }
  }

  Future<void> _serialize(Future<void> Function() task) {
    final result = _storageQueue.then((_) => task());
    _storageQueue = result.catchError((Object _) {});
    return result;
  }

  Future<void> _accept(Tokens tokens, int expected) async {
    _check(expected);
    try {
      await _serialize(() => _store.write(tokens.refresh));
    } catch (_) {
      try {
        await _api.logout(tokens.access);
      } catch (_) {}
      throw const ApiFailure('تعذّر تسجيل الدخول. حاول مجدداً.');
    }
    _check(expected);
    _access = tokens.access;
  }

  Future<Account> login(String name, String password) async {
    final expected = ++_epoch;
    final tokens = await _api.login(name.trim(), password);
    try {
      await _accept(tokens, expected);
      return await profile();
    } catch (_) {
      if (_epoch == expected) await logout();
      rethrow;
    }
  }

  Future<Account?> restore() async {
    final expected = _epoch;
    await _storageQueue;
    final saved = await _store.read();
    _check(expected);
    if (saved == null) return null;
    if (!active) await _renew(expected, saved);
    return profile();
  }

  Future<Account> profile() =>
      authorized((access) => _api.me(access), retryRead: true);

  Future<T> authorized<T>(
    Future<T> Function(String access) request, {
    bool retryRead = false,
  }) async {
    final expected = _epoch;
    final used = _access;
    if (used == null) {
      throw const ApiFailure('سجّل الدخول مجدداً.', status: 401);
    }
    try {
      final result = await request(used);
      _check(expected);
      return result;
    } on ApiFailure catch (failure) {
      _check(expected);
      if (failure.status != 401) rethrow;
      // A late 401 may refer to a token already replaced by another request.
      final fresh = used == _access ? await _renew(expected) : _access!;
      _check(expected);
      if (!retryRead) {
        throw const ApiFailure('تحقّق من البيانات وجرّب الإجراء مجدداً.');
      }
      try {
        final result = await request(fresh);
        _check(expected);
        return result;
      } on ApiFailure catch (retry) {
        if (retry.status == 401 && expected == _epoch && fresh == _access) {
          await _expire('سجّل الدخول مجدداً للمتابعة.');
        }
        rethrow;
      }
    }
  }

  Future<String> _renew(int expected, [String? saved]) {
    return _refreshing ??= _rotate(expected, saved).whenComplete(() {
      if (expected == _epoch) _refreshing = null;
    });
  }

  Future<String> _rotate(int expected, String? saved) async {
    try {
      final current = saved ?? await _store.read();
      _check(expected);
      if (current == null) {
        throw const ApiFailure('سجّل الدخول مجدداً.', status: 401);
      }
      // A process killed mid-rotation must not reuse a potentially spent token.
      await _serialize(_store.clear);
      _check(expected);
      final Tokens tokens;
      try {
        tokens = await _api.refresh(current);
      } on ApiFailure catch (failure) {
        _check(expected);
        if (failure.notSent || failure.status == 429) {
          await _serialize(() => _store.write(current));
        }
        rethrow;
      }
      await _accept(tokens, expected);
      return tokens.access;
    } catch (error) {
      _check(expected);
      if (error is ApiFailure && (error.notSent || error.status == 429)) {
        rethrow;
      }
      // The server may have rotated the credential even when the response was lost.
      const message = 'ما قدر التطبيق يفتح حسابك. سجّل الدخول مجدداً.';
      await _expire(message);
      throw const ApiFailure(message);
    }
  }

  Future<void> _expire(String message) async {
    final clearing = _clear();
    onExpired?.call(message);
    await clearing;
  }

  Future<void> _clear() {
    _epoch++;
    _access = null;
    _refreshing = null;
    return _serialize(_store.clear);
  }

  Future<bool> logout({bool all = false, bool alreadyRevoked = false}) async {
    final access = _access;
    final clearing = _clear();
    var confirmed = alreadyRevoked;
    try {
      if (access != null && !alreadyRevoked) {
        await _api.logout(access, all: all);
        confirmed = true;
      }
    } catch (_) {
      confirmed = false;
    } finally {
      await clearing;
    }
    return confirmed;
  }
}
