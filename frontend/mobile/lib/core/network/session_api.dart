import 'package:dio/dio.dart';
import '../../features/auth/repositories/auth_repository.dart';
import 'api_client.dart';

typedef Json = Map<String, dynamic>;

/// Session boundary for protected endpoints. Only reads can be replayed.
class SessionApi {
  SessionApi(this._client, this._session);
  final ApiClient _client;
  final AuthRepository _session;
  Future<dynamic> get(
    String path,
    CancelToken cancel, {
    Json? query,
    bool bytes = false,
  }) => _session.authorized(
    (token) => _client.send(
      'GET',
      path,
      token: token,
      cancel: cancel,
      query: query,
      bytes: bytes,
    ),
    retryRead: true,
  );
  Future<dynamic> write(
    String method,
    String path, {
    Json? body,
    Json? query,
  }) => _session.authorized(
    (token) =>
        _client.send(method, path, token: token, body: body, query: query),
  );
}
