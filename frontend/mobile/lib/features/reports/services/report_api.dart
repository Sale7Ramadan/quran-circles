import 'package:dio/dio.dart';
import '../../../core/network/session_api.dart';

class ReportApi {
  ReportApi(this.api);
  final SessionApi api;
  Future<Json> get(
    String mosque,
    String type,
    Json query,
    CancelToken ct,
  ) async => await api.get('mosques/$mosque/reports/$type', ct, query: query);
}
