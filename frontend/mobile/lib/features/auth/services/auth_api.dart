import '../../../core/network/api_client.dart';
import '../models/account.dart';

class AuthApi {
  AuthApi(this.client);
  final ApiClient client;
  Future<Tokens> login(String name, String password) async => Tokens.fromJson(
    await client.send(
      'POST',
      'auth/login',
      body: {'userName': name, 'password': password, 'deviceName': 'Android'},
    ),
  );
  Future<Tokens> refresh(String token) async => Tokens.fromJson(
    await client.send('POST', 'auth/refresh', body: {'refreshToken': token}),
  );
  Future<Account> me(String access) async =>
      Account.fromJson(await client.send('GET', 'auth/me', token: access));
  Future<void> logout(String access, {bool all = false}) async {
    await client.send(
      'POST',
      all ? 'auth/logout-all' : 'auth/logout',
      token: access,
    );
  }
}
