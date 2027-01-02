import 'package:dio/dio.dart';

import '../../../core/network/api_client.dart';
import '../../../shared/load_model.dart';
import '../models/teacher_check_in.dart';
import '../repositories/teacher_attendance_repository.dart';

class TeacherAttendanceModel extends LoadModel<TeacherCheckIn> {
  TeacherAttendanceModel(this._repo) : super.custom();

  static const topicLimit = 300;
  final TeacherAttendanceRepository _repo;
  bool saving = false;
  String? feedback;

  @override
  Future<TeacherCheckIn> fetch(CancelToken cancel) => _repo.today(cancel);

  Future<void> submit(String topic) async {
    final current = value;
    if (disposed || busy || saving || current == null || !current.canSubmit) {
      return;
    }
    final trimmed = topic.trim();
    if (trimmed.isEmpty || trimmed.length > topicLimit) {
      feedback = 'اكتب موضوع الدرس بما لا يزيد على ٣٠٠ حرف.';
      notifyListeners();
      return;
    }

    saving = true;
    feedback = null;
    notifyListeners();
    try {
      final receipt = await _repo.submit(current.date, trimmed);
      if (!disposed) value = receipt;
    } catch (error) {
      if (!disposed) {
        if (error is ApiFailure &&
            (error.status == 409 || error.status == null && !error.notSent)) {
          await load();
          if (value?.canSubmit == true) {
            feedback = 'تأكد من تاريخ الحضور، ثم أرسل الموضوع مجدداً.';
          }
        } else {
          feedback = explain(error);
        }
      }
    } finally {
      saving = false;
      if (!disposed) notifyListeners();
    }
  }
}
