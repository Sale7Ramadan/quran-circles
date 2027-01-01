import '../../../core/network/api_client.dart';

class DeviceApi {
  DeviceApi(this._client);
  final ApiClient _client;
  Future<void> register(String token, String fid) async {
    await _client.send(
      'PUT',
      'devices/current',
      token: token,
      body: {'fid': fid},
    );
  }

  Future<void> unregister(String token) async {
    await _client.send('DELETE', 'devices/current', token: token);
  }
}
