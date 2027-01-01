import 'dart:typed_data';
import 'package:dio/dio.dart';
import '../../../core/network/api_client.dart';

class LibraryApi {
  LibraryApi(this._client);
  final ApiClient _client;
  Future<List<dynamic>> categories(CancelToken cancel) async =>
      await _client.send('GET', 'library/categories', cancel: cancel) as List;
  Future<Map<String, dynamic>> contents(
    String? category,
    String search,
    int page,
    CancelToken token,
  ) async => await _client.send(
    'GET',
    category == null
        ? 'library/contents'
        : 'library/categories/$category/contents',
    query: {'page': page, if (search.isNotEmpty) 'search': search},
    cancel: token,
  );
  Future<Map<String, dynamic>> lesson(String id, CancelToken t) async =>
      await _client.send('GET', 'library/contents/$id', cancel: t);
  Future<List> sections(String id, CancelToken t) async =>
      await _client.send('GET', 'library/contents/$id/sections', cancel: t);
  Future<Uint8List> image(String resource, CancelToken t) async =>
      await _client.send('GET', 'library/$resource', bytes: true, cancel: t);
  Uri audio(String id) => _client.publicAudio(id);
}
