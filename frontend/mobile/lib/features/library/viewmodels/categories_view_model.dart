import 'package:dio/dio.dart';
import '../../../shared/list_view_model.dart';
import '../models/category.dart';
import '../repositories/library_repository.dart';

class CategoriesViewModel extends ListViewModel<LibraryCategory> {
  CategoriesViewModel(this._repository);
  final LibraryRepository _repository;
  @override
  Future<List<LibraryCategory>> fetch(CancelToken token) =>
      _repository.categories(token);
}
