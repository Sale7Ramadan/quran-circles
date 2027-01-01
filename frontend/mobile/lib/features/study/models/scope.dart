import '../../../core/network/session_api.dart';
import '../../auth/models/account.dart';

class Circle {
  Circle.from(Json j)
    : id = j['circleId'],
      name = j['circleName'],
      mosque = j['mosqueId'],
      place = j['mosqueName'],
      assignment = j['assignmentId'],
      active =
          j['isCircleActive'] == true &&
          j['isMosqueActive'] == true &&
          j['endedAt'] == null,
      ended = j['endedAt'];
  final String id, name, mosque, place, assignment;
  final String? ended;
  final bool active;
}

class Learner {
  const Learner(
    this.role,
    this.id,
    this.name,
    this.mosque, {
    this.circle,
    this.note = '',
    this.enrollment,
    this.enabled = false,
  });
  final Role role;
  final String id, name, mosque, note;
  final Circle? circle;
  final String? enrollment;
  final bool enabled;
  bool get teacher => role == Role.teacher;
  bool get canCreate => teacher && enabled && circle?.active == true;
  bool editable(Json data) =>
      canCreate &&
      data['isClosed'] == false &&
      data['assignmentId'] == circle?.assignment &&
      data['enrollmentId'] == enrollment;
  String get scope => 'mosques/$mosque/students/$id';
  String get path => switch (role) {
    Role.student => 'student',
    Role.guardian => 'guardian/children/$id',
    Role.teacher => scope,
    _ => throw StateError('Unsupported role'),
  };
  factory Learner.child(Json j) => Learner(
    Role.guardian,
    j['id'],
    j['fullName'],
    j['mosqueId'],
    note: [
      j['mosqueName'],
      j['circleName'],
      j['educationLevelName'],
    ].whereType<String>().join(' · '),
  );
  factory Learner.roster(Json j, Circle circle) => Learner(
    Role.teacher,
    j['studentId'],
    j['fullName'],
    circle.mosque,
    circle: circle,
    enrollment: j['enrollmentId'],
    enabled: j['isAccountActive'] == true,
    note: j['isAccountActive'] == true
        ? j['educationLevelName'] ?? ''
        : 'الحساب موقوف',
  );
}

class Schedule {
  Schedule.from(Json j)
    : circle = j['circleName'],
      place = j['mosqueName'],
      weekday = j['dayOfWeek'],
      start = j['startTime'].toString().substring(0, 5),
      end = j['endTime'].toString().substring(0, 5);
  final String circle, place, start, end;
  final int weekday;
}

class Contact {
  Contact.from(Json j) : role = j['role'], number = j['phoneNumber'];
  final String role, number;
  Uri? get whatsapp {
    final cleaned = number
        .replaceAll(RegExp(r'[\s()\-]'), '')
        .replaceFirst(RegExp(r'^(\+|00)'), '');
    if (!RegExp(r'^[1-9]\d{7,14}$').hasMatch(cleaned)) return null;
    return Uri.https('wa.me', '/$cleaned');
  }
}

class StudySummary {
  StudySummary.from(Json j)
    : recitations = j['recitations']['recordCount'],
      memorized = j['recitations']['uniquePages'],
      revisions = j['revisions']['recordCount'],
      reviewed = j['revisions']['uniquePages'],
      tasks = j['homeworks']['recordCount'];
  final int recitations, memorized, revisions, reviewed, tasks;
}
