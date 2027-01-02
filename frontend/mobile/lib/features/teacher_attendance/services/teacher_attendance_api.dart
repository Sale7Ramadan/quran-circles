import 'package:dio/dio.dart';

import '../../../core/network/session_api.dart';
import '../../study/models/scope.dart';

class TeacherAttendanceApi {
  TeacherAttendanceApi(this._session, Circle circle)
    : _path =
          'mosques/${circle.mosque}/circles/${circle.id}/teacher-attendance/today';

  final SessionApi _session;
  final String _path;

  Future<Json> today(CancelToken cancel) async =>
      await _session.get(_path, cancel) as Json;

  Future<Json> submit(String date, String topic) async =>
      await _session.write(
            'POST',
            _path,
            body: {'date': date, 'lessonTopic': topic},
          )
          as Json;
}
