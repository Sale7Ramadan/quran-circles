import 'package:dio/dio.dart';
import '../models/category.dart';
import '../services/library_api.dart';

class LibraryRepository {
  LibraryRepository(this._api);
  final LibraryApi _api;
  Future<List<LibraryCategory>> categories(CancelToken cancel) async =>
      (await _api.categories(
        cancel,
      )).map((row) => LibraryCategory.fromJson(row)).toList();
}
