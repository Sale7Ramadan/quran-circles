import 'package:dio/dio.dart';
import '../../auth/repositories/auth_repository.dart';
import '../services/account_api.dart';
import '../models/session.dart';

class AccountRepository {
  AccountRepository(this._api, this._auth);
  final AccountApi _api;
  final AuthRepository _auth;

  Future<List<Session>> sessions(CancelToken cancel) async {
    final data = await _auth.authorized(
      (token) => _api.sessions(token, cancel),
      retryRead: true,
    );
    return data.map((item) => Session.fromJson(item)).toList();
  }

  Future<void> revoke(String? id) =>
      _auth.authorized((token) => _api.revoke(token, id));
  Future<void> password(String oldPassword, String newPassword) => _auth
      .authorized((token) => _api.password(token, oldPassword, newPassword));
}
