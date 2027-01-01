import 'dart:async';
import 'package:flutter/foundation.dart';
import '../services/device_api.dart';
import '../../auth/repositories/auth_repository.dart';
import '../services/messaging_service.dart';

enum Registration { unavailable, disabled, pending, active, failed }

class DeviceRepository {
  DeviceRepository(this._auth, this._client, this._messaging);
  final AuthRepository _auth;
  final DeviceApi _client;
  Timer? _timeout;
  final MessagingService? _messaging;
  final state = ValueNotifier(Registration.unavailable);
  StreamSubscription<String>? _subscription;
  Future<void> _queue = Future.value();
  int _generation = 0;

  // Finish unregistering the previous installation before accepting new callbacks.
  void _enqueue(Future<void> Function() work, int generation) {
    _queue = _queue
        .then((_) async {
          if (_generation == generation) await work();
        })
        .catchError((Object _) {
          if (_generation == generation) state.value = Registration.failed;
        });
  }

  void sync({bool ask = false}) {
    final messaging = _messaging;
    if (messaging == null || !_auth.active) return;
    final generation = ++_generation;
    final epoch = _auth.epoch;
    bool current() => generation == _generation && _auth.epoch == epoch;
    _timeout?.cancel();
    state.value = Registration.pending;
    _enqueue(() async {
      await _subscription?.cancel();
      _subscription = null;
      final allowed = await messaging.allowed(ask: ask);
      if (!current()) return;
      if (!allowed) {
        state.value = Registration.disabled;
        try {
          await _auth.authorized(_client.unregister);
        } finally {
          await messaging.unregister();
        }
        return;
      }
      _subscription = messaging.registrations.listen(
        (fid) {
          if (!current() || fid.isEmpty) return;
          _enqueue(() async {
            if (!current()) return;
            await _auth.authorized((token) => _client.register(token, fid));
            if (current()) state.value = Registration.active;
          }, generation);
        },
        onError: (Object _) {
          if (current()) state.value = Registration.failed;
        },
      );
      _timeout = Timer(const Duration(seconds: 30), () {
        if (current() && state.value == Registration.pending) {
          state.value = Registration.failed;
        }
      });
      await messaging.register().timeout(const Duration(seconds: 30));
    }, generation);
  }

  void stop() {
    _timeout?.cancel();
    final wasRegistered = state.value != Registration.unavailable;
    _generation++;
    state.value = Registration.unavailable;
    final old = _subscription;
    _subscription = null;
    if (wasRegistered) {
      _queue = _queue
          .then((_) async {
            await old?.cancel();
            await _messaging?.unregister();
          })
          .catchError((Object _) {});
    }
  }
}
