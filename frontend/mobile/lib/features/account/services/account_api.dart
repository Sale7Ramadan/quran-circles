import 'package:dio/dio.dart';
import '../../../core/network/api_client.dart';

class AccountApi {
  AccountApi(this._api);
  final ApiClient _api;
  Future<List<dynamic>> sessions(String token, CancelToken cancel) async =>
      await _api.send('GET', 'auth/sessions', token: token, cancel: cancel)
          as List;
  Future<void> revoke(String token, String? id) async {
    await _api.send(
      id == null ? 'POST' : 'DELETE',
      id == null ? 'auth/logout-others' : 'auth/sessions/$id',
      token: token,
    );
  }

  Future<void> password(
    String token,
    String oldPassword,
    String newPassword,
  ) async {
    await _api.send(
      'POST',
      'auth/change-password',
      token: token,
      body: {'currentPassword': oldPassword, 'newPassword': newPassword},
    );
  }
}
