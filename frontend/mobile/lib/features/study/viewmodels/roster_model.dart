import 'dart:async';
import 'package:dio/dio.dart';
import '../../../shared/load_model.dart';
import '../models/scope.dart';
import '../repositories/study_repository.dart';

class RosterModel extends PageModel<Learner> {
  RosterModel(this.repo, this.circle) : super.custom();
  final StudyRepository repo;
  final Circle circle;
  @override
  Future<PageData<Learner>> fetch(CancelToken cancel) =>
      repo.roster(circle, _search, page, cancel);
  String _search = '';
  Timer? _timer;
  void search(String value) {
    _timer?.cancel();
    _timer = Timer(const Duration(milliseconds: 300), () {
      _search = value.trim();
      move(1);
    });
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }
}
