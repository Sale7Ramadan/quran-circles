import 'dart:async';

import 'package:flutter/foundation.dart';
import '../../../core/network/api_client.dart';
import '../../../shared/load_model.dart';
import '../../devices/services/messaging_service.dart';
import '../models/inbox_item.dart';
import '../repositories/inbox_repository.dart';

class InboxModel extends ChangeNotifier {
  InboxModel(this._repo) : count = LoadModel(_repo.count);
  final InboxRepository _repo;
  final LoadModel<int> count;
  late final list = PageModel<InboxItem>(
    (page, t) => _repo.page(page, unread, t),
  );
  bool unread = false, marking = false, opened = false, _disposed = false;
  String? message;
  StreamSubscription<Object?>? _foreground, _taps;
  Future<void> observe(
    FirebaseDevices devices,
    ValueChanged<String> open,
  ) async {
    void onTap(Object? value) {
      final id = InboxItem.pushId(value);
      if (!_disposed && id != null) open(id);
    }

    try {
      await devices.ready;
      if (_disposed) return;
      _foreground = devices.foreground.listen((_) {
        refresh();
      });
      _taps = devices.openedIds.listen(onTap);
      final initial = await devices.initialId();
      if (initial != null) onTap(initial);
    } catch (_) {
      /* The API inbox remains available without push. */
    }
  }

  void refresh() {
    if (_disposed) return;
    count.load();
    if (opened) list.move(1);
  }

  void filter(bool onlyUnread) {
    unread = onlyUnread;
    list.move(1);
    notifyListeners();
  }

  LoadModel<InboxItem> detail(String id) => LoadModel((t) => _repo.one(id, t));
  Future<void> mark(String? id) async {
    if (_disposed || marking) return;
    marking = true;
    message = null;
    notifyListeners();
    try {
      await _repo.mark(id);
      refresh();
    } catch (e) {
      message = explain(e);
    } finally {
      marking = false;
      if (!_disposed) notifyListeners();
    }
  }

  @override
  void dispose() {
    _disposed = true;
    _foreground?.cancel();
    _taps?.cancel();
    count.dispose();
    list.dispose();
    super.dispose();
  }
}
