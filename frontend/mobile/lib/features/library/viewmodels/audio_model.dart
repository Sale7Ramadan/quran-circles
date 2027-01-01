import 'dart:async';
import 'package:flutter/foundation.dart';
import 'package:just_audio/just_audio.dart';

class AudioModel extends ChangeNotifier {
  AudioPlayer? _player;
  StreamSubscription<PlayerState>? _states;
  StreamSubscription<PlayerException>? _errors;
  String? current, error;
  bool _disposed = false;
  int _playRequest = 0;
  bool get playing =>
      _player?.playing == true &&
      _player?.processingState != ProcessingState.completed;
  bool get loading => [
    ProcessingState.loading,
    ProcessingState.buffering,
  ].contains(_player?.processingState);
  Duration get duration => _player?.duration ?? Duration.zero;
  Stream<Duration>? get position => _player?.positionStream;
  void _notify() {
    if (!_disposed) notifyListeners();
  }

  void _failed() {
    error = 'تعذّر تشغيل الصوت. تحقق من الاتصال وحاول مجدداً.';
    _notify();
  }

  Future<void> toggle(String id, Uri resource) async {
    final request = ++_playRequest;
    try {
      final player = _player ??= AudioPlayer();
      _states ??= player.playerStateStream.listen((_) {
        _notify();
      });
      _errors ??= player.errorStream.listen((_) {
        _failed();
      });
      if (current != id || error != null) {
        error = null;
        current = id;
        _notify();
        await player.setUrl(resource.toString());
        if (current != id || _disposed) return;
      } else if (playing) {
        await player.pause();
        return;
      }
      if (player.processingState == ProcessingState.completed) {
        await player.seek(Duration.zero);
      }
      if (!_disposed && current == id && request == _playRequest) {
        await player.play();
      }
    } on PlayerInterruptedException {
      return;
    } catch (_) {
      if (current == id) _failed();
    }
  }

  Future<void> seek(double ms) async {
    try {
      await _player?.seek(Duration(milliseconds: ms.round()));
    } catch (_) {
      _failed();
    }
  }

  void pause() {
    _playRequest++;
    _player?.pause();
  }

  @override
  void dispose() {
    _disposed = true;
    _states?.cancel();
    _errors?.cancel();
    _player?.dispose();
    super.dispose();
  }
}
