import 'package:flutter/material.dart';
import '../../../core/network/session_api.dart';
import '../../study/models/scope.dart';

enum RecordKind {
  recitation(
    'recitations',
    'التسميع',
    'recitationAt',
    Icons.menu_book_outlined,
  ),
  revision('revisions', 'المراجعة', 'revisionAt', Icons.replay_outlined),
  homework('homeworks', 'الواجبات', 'createdAt', Icons.assignment_outlined),
  exam('examinations', 'الاختبارات', 'examinationAt', Icons.quiz_outlined),
  attendance('attendance', 'الحضور', 'date', Icons.fact_check_outlined);

  const RecordKind(this.path, this.label, this.timeKey, this.icon);
  bool get hasRating => this == recitation || this == revision;
  final String path, label, timeKey;
  final IconData icon;
}

const ratings = {1: 'ممتاز', 2: 'جيد جداً', 3: 'جيد', 4: 'بحاجة لإعادة'};
String ratingLabel(int? rating) => ratings[rating] ?? 'غير مقيّم';

const attendanceLabels = ['غير مسجّل', 'حاضر', 'غائب', 'بعذر'];
const textFields = {
  'memorizationText': 'نص الحفظ',
  'recitationText': 'نص التسميع',
  'revisionText': 'نص المراجعة',
  'description': 'وصف الواجب',
  'notes': 'ملاحظات',
};

class StudyRecord {
  StudyRecord(this.kind, this.data, Learner learner)
    : editable = learner.editable(data);
  final RecordKind kind;
  final Json data;
  final bool editable;
  String get id => data['id'];
  String get date => data[kind.timeKey];
  String get heading => switch (kind) {
    RecordKind.exam => data['title'],
    RecordKind.attendance => attendanceLabels[data['status']],
    _ =>
      'الجزء ${data["juzNumber"]} · ص ${data["fromPage"]}${data["fromPage"] == data["toPage"] ? "" : " إلى ${data["toPage"]}"}',
  };
  String get rating => ratingLabel(data['rating']);
  String get result => data['result'] == 1 ? 'ناجح' : 'راسب';
  List<Json> get questions => (data['questions'] as List? ?? []).cast<Json>();
}

class QuestionDraft {
  QuestionDraft([Json? q])
    : number = q?['questionNumber']?.toString() ?? '',
      text = q?['questionText'] ?? '',
      max = q == null ? '1' : _scoreText(q['maxScore']),
      score = _scoreText(q?['obtainedScore']),
      note = q?['notes'] ?? '';
  String number, text, max, score, note;
  static String _scoreText(Object? value) => switch (value) {
    num score when score == score.truncate() => score.toInt().toString(),
    num score => score.toString(),
    _ => '',
  };

  Json encode() {
    final limit = int.tryParse(max);
    final earned = int.tryParse(score);
    if (limit == null ||
        earned == null ||
        limit < 1 ||
        limit > 999999 ||
        earned < 0 ||
        earned > limit) {
      throw const FormatException(
        'أدخل الدرجة العظمى والمحصلة بأعداد صحيحة. العظمى تبدأ من 1 والمحصلة بين صفر والدرجة العظمى.',
      );
    }
    return {
      'questionNumber': int.tryParse(number),
      'questionText': text.trim(),
      'notes': note.trim(),
      'maxScore': limit,
      'obtainedScore': earned,
    };
  }
}
