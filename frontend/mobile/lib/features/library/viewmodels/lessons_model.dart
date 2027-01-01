import 'dart:async';
import 'package:dio/dio.dart';
import '../../../shared/load_model.dart';
import '../models/lesson.dart';
import '../repositories/library_repository.dart';

class LessonsModel extends PageModel<Lesson> {
  LessonsModel(this.repo, this.category) : super.custom();
  final LibraryRepository repo;
  final String? category;
  String _search = '';

  Timer? _timer;
  void search(String text) {
    _timer?.cancel();
    _timer = Timer(const Duration(milliseconds: 300), () {
      _search = text.trim();
      move(1);
    });
  }

  @override
  Future<PageData<Lesson>> fetch(CancelToken cancel) =>
      repo.contents(category, _search, page, cancel);
  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }
}
