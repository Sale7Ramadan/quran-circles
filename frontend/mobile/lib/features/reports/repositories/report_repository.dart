import 'package:dio/dio.dart';
import '../../../core/network/session_api.dart';
import '../models/report.dart';
import '../services/report_api.dart';

class ReportRepository {
  ReportRepository(this.api, this.mosque, {this.circleId, this.studentId});
  final ReportApi api;
  final String mosque;
  final String? circleId, studentId;
  Future<StudyReport> read(String type, Json filter, CancelToken ct) async =>
      StudyReport(
        await api.get(mosque, type, {
          ...filter,
          if (circleId != null) 'circleId': circleId,
          if (studentId != null) 'studentId': studentId,
        }, ct),
      );
}
