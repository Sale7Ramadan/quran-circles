import 'package:dio/dio.dart';
import '../../../shared/load_model.dart';
import '../../../shared/dates.dart';
import '../models/report.dart';
import '../repositories/report_repository.dart';

class ReportModel extends LoadModel<StudyReport> {
  ReportModel(this.repo) : super.custom();
  final ReportRepository repo;
  DateTime end = damascusToday();
  late DateTime start = DateTime(end.year, end.month);
  String type = 'students';
  bool history = false;
  int page = 1;
  @override
  Future<StudyReport> fetch(CancelToken cancel) => repo.read(type, {
    'from': day(start),
    'to': day(end),
    'page': page,
    if (history) 'history': true,
  }, cancel);
  void update({
    DateTime? from,
    DateTime? to,
    String? group,
    bool? detailed,
    int number = 1,
  }) {
    start = from ?? start;
    end = to ?? end;
    type = group ?? type;
    history = detailed ?? history;
    page = number;
    load();
  }
}
