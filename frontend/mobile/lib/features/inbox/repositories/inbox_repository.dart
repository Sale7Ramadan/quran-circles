import 'package:dio/dio.dart';
import '../../../shared/load_model.dart';
import '../models/inbox_item.dart';
import '../services/inbox_api.dart';

class InboxRepository {
  InboxRepository(this._api);
  final InboxApi _api;
  Future<int> count(CancelToken t) async => (await _api.count(t))['count'];
  Future<PageData<InboxItem>> page(
    int page,
    bool unread,
    CancelToken t,
  ) async => PageData.parse(await _api.page(page, unread, t), InboxItem.from);
  Future<InboxItem> one(String id, CancelToken t) async =>
      InboxItem.from(await _api.one(id, t));
  Future<void> mark(String? id) => _api.read(id);
}
