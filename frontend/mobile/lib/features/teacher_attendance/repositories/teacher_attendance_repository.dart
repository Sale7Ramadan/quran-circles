import 'package:dio/dio.dart';

import '../models/teacher_check_in.dart';
import '../services/teacher_attendance_api.dart';

class TeacherAttendanceRepository {
  TeacherAttendanceRepository(this._api);
  final TeacherAttendanceApi _api;

  Future<TeacherCheckIn> today(CancelToken cancel) async =>
      TeacherCheckIn.from(await _api.today(cancel));

  Future<TeacherCheckIn> submit(String date, String topic) async =>
      TeacherCheckIn.from(await _api.submit(date, topic));
}
