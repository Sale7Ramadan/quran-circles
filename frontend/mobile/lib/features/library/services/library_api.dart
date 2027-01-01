import 'package:dio/dio.dart';
import '../../../core/network/api_client.dart';

class LibraryApi {
  LibraryApi(this._client);
  final ApiClient _client;
  Future<List<dynamic>> categories(CancelToken cancel) async =>
      await _client.send('GET', 'library/categories', cancel: cancel) as List;
}
