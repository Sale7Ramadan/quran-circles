import '../../../core/network/session_api.dart';

class TeacherCheckIn {
  TeacherCheckIn.from(Json data)
    : date = data['date'] as String,
      canSubmit = data['canSubmit'] == true,
      topic = data['lessonTopic'] as String?,
      submitted = data['submittedAt'] != null;

  final String date;
  final bool canSubmit, submitted;
  final String? topic;
}
