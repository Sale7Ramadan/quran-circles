import 'package:dio/dio.dart';
import '../../../core/network/session_api.dart';

class InboxApi {
  InboxApi(this.api);
  final SessionApi api;
  Future<Json> count(CancelToken t) async =>
      await api.get('notifications/unread-count', t);
  Future<Json> page(int page, bool unread, CancelToken t) async =>
      await api.get(
        'notifications',
        t,
        query: {'page': page, if (unread) 'read': false},
      );
  Future<Json> one(String id, CancelToken t) async =>
      await api.get('notifications/$id', t);
  Future<void> read(String? id) async {
    await api.write(
      'PATCH',
      id == null ? 'notifications/read-all' : 'notifications/$id/read',
    );
  }
}
