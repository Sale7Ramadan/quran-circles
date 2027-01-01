import 'package:dio/dio.dart';
import '../../../core/network/session_api.dart';
import '../../study/models/scope.dart';
import '../models/record.dart';

class RecordsApi {
  RecordsApi(this.api, this.learner, this.kind);
  final SessionApi api;
  final Learner learner;
  final RecordKind kind;
  String get path => '${learner.path}/${kind.path}';
  Future<Json> list(int page, CancelToken ct) async =>
      await api.get(path, ct, query: {'page': page});
  Future<Json> one(String id, CancelToken ct) async =>
      await api.get('$path/$id', ct);
  Future<Json> attendanceSummary(CancelToken ct) async =>
      await api.get('$path/summary', ct);
  Future<Json?> save(String? id, Json data) async {
    final result = await api.write(
      id == null
          ? 'POST'
          : kind == RecordKind.exam
          ? 'PUT'
          : 'PATCH',
      id == null ? path : '$path/$id',
      body: data,
    );
    return result is Json && result['id'] is String ? result : null;
  }

  Future<void> remove(String id, int version) async {
    await api.write('DELETE', '$path/$id', body: {'version': version});
  }
}
