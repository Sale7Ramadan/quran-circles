import 'package:dio/dio.dart';
import '../../../core/network/session_api.dart';
import '../../study/models/scope.dart';

class AttendanceApi {
  AttendanceApi(this.api, Circle c)
    : path = 'mosques/${c.mosque}/circles/${c.id}/attendance';
  final SessionApi api;
  final String path;
  Future<Json> board(String date, int page, CancelToken t) async =>
      await api.get(path, t, query: {'date': date, 'page': page});
  Future<void> save(String date, List<Json> changes) async {
    await api.write(
      'PATCH',
      path,
      body: {'students': changes},
      query: {'date': date},
    );
  }

  Future<void> delete(String id, int version) async {
    await api.write('DELETE', '$path/$id', body: {'version': version});
  }
}
