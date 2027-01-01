import 'dart:typed_data';
import '../../../shared/load_model.dart';
import '../models/lesson.dart';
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
  Future<PageData<Lesson>> contents(
    String? category,
    String search,
    int page,
    CancelToken t,
  ) async => PageData.parse(
    await _api.contents(category, search, page, t),
    Lesson.from,
  );
  Future<Lesson> read(String id, CancelToken t) async {
    final content = await _api.lesson(id, t);
    final sections = await _api.sections(id, t);
    return Lesson.from(content, sections.map((j) => Section.from(j)).toList());
  }

  Future<Uint8List> image(String resource, CancelToken t) =>
      _api.image(resource, t);
  Uri audio(String id) => _api.audio(id);
}
