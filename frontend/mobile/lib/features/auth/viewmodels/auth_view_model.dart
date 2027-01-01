import 'dart:async';
import 'package:flutter/foundation.dart';
import '../../../core/network/api_client.dart';
import '../../devices/repositories/device_repository.dart';
import '../models/account.dart';
import '../repositories/auth_repository.dart';

enum Phase { restoring, offline, signedOut, signedIn, leaving }

class AuthViewModel extends ChangeNotifier {
  AuthViewModel(this._repository, this.devices) {
    _repository.onExpired = _expired;
  }
  final AuthRepository _repository;
  final DeviceRepository devices;
  Phase phase = Phase.restoring;
  Account? account;
  String? message;
  bool busy = false;
  int remaining = 0;
  Timer? _timer;
  bool _checking = false;
  bool cleanupRequired = false;

  void _expired(String reason) {
    devices.stop();
    account = null;
    phase = Phase.signedOut;
    message = reason;
    notifyListeners();
  }

  void _accept(Account? value) {
    account = value;
    phase = value == null ? Phase.signedOut : Phase.signedIn;
    message = null;
    if (value?.role == Role.guardian) devices.sync();
  }

  void _failure(Object error) {
    message = explain(error);
    if (error is ApiFailure && error.retryAfter != null) {
      remaining = error.retryAfter!.clamp(0, 86400);
      _timer?.cancel();
      if (remaining > 0) {
        _timer = Timer.periodic(const Duration(seconds: 1), (timer) {
          if (--remaining == 0) {
            timer.cancel();
            message = null;
          }
          notifyListeners();
        });
      }
    }
  }

  Future<void> restore() async {
    if (cleanupRequired) {
      await logout();
      return;
    }
    if (busy || remaining > 0) return;
    busy = true;
    phase = Phase.restoring;
    notifyListeners();
    try {
      _accept(await _repository.restore());
    } catch (error) {
      if (phase == Phase.restoring) {
        phase = Phase.offline;
        _failure(error);
      }
    } finally {
      busy = false;
      notifyListeners();
    }
  }

  Future<void> login(String name, String password) async {
    if (busy || phase != Phase.signedOut || remaining > 0) return;
    busy = true;
    message = null;
    notifyListeners();
    try {
      _accept(await _repository.login(name, password));
    } catch (error) {
      _failure(error);
    } finally {
      busy = false;
      notifyListeners();
    }
  }

  Future<void> resume() async {
    if (phase != Phase.signedIn || busy || _checking || remaining > 0) return;
    final previous = account;
    _checking = true;
    try {
      final live = await _repository.profile();
      if (account != previous || phase != Phase.signedIn) return;
      if (previous?.id != live.id ||
          previous?.sessionId != live.sessionId ||
          previous?.role != live.role) {
        await logout();
        return;
      }
      _accept(live);
      notifyListeners();
    } catch (error) {
      if (account == previous && phase == Phase.signedIn) {
        _failure(error);
        notifyListeners();
      }
    } finally {
      _checking = false;
    }
  }

  Future<void> logout({bool all = false, bool passwordChanged = false}) async {
    if (phase == Phase.leaving || busy) return;
    devices.stop();
    phase = Phase.leaving;
    account = null;
    message = null;
    remaining = 0;
    _timer?.cancel();
    notifyListeners();
    try {
      final confirmed = await _repository.logout(
        all: all,
        alreadyRevoked: passwordChanged,
      );
      cleanupRequired = false;
      if (!confirmed) {
        message = 'تم الخروج من التطبيق. ما قدرنا نتأكد إن تسجيل الخروج اكتمل.';
      }
      if (passwordChanged) message = 'تغيّرت كلمة المرور. سجّل الدخول مجدداً.';
      phase = Phase.signedOut;
    } catch (_) {
      cleanupRequired = true;
      phase = Phase.offline;
      message = 'تعذّر تسجيل الخروج من هالجهاز. جرّب مرة تانية.';
    }
    notifyListeners();
  }

  @override
  void dispose() {
    _repository.onExpired = null;
    _timer?.cancel();
    devices.stop();
    super.dispose();
  }
}
