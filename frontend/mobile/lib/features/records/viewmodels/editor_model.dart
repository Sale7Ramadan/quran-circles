import 'package:flutter/foundation.dart';
import '../../../core/network/api_client.dart';
import '../../../core/network/session_api.dart';
import '../models/record.dart';
import '../repositories/records_repository.dart';

class EditorModel extends ChangeNotifier {
  EditorModel(this.repo, this.kind, this.record) {
    if (record != null) {
      final data = record!.data;
      for (final key in [
        'juzNumber',
        'fromPage',
        'toPage',
        'title',
        ...textFields.keys,
      ]) {
        if (data[key] != null) fields[key] = data[key].toString();
      }
      result = data['result'];
      if (data['dueDate'] != null) due = DateTime.parse(data['dueDate']);
      questions.addAll(record!.questions.map(QuestionDraft.new));
    }
    if (kind == RecordKind.exam && questions.isEmpty) addQuestion();
  }
  final RecordsRepository repo;
  final RecordKind kind;
  final StudyRecord? record;
  final fields = <String, String>{};
  final questions = <QuestionDraft>[];
  int? result;
  DateTime? due, occurred;
  bool busy = false, review = false, _disposed = false;
  String? error;
  void addQuestion() {
    if (questions.length >= 100) return;
    var n = 1;
    while (questions.any((q) => q.number == '$n')) {
      n++;
    }
    questions.add(QuestionDraft()..number = '$n');
    notifyListeners();
  }

  void remove(QuestionDraft q) {
    questions.remove(q);
    notifyListeners();
  }

  void setDate(DateTime? date) {
    if (kind == RecordKind.homework) {
      due = date;
    } else {
      occurred = date;
    }
    notifyListeners();
  }

  Json payload() {
    final data = <String, dynamic>{};
    String? field(String k) =>
        fields[k]?.trim().isEmpty == false ? fields[k]!.trim() : null;
    if (kind == RecordKind.exam) {
      if (result == null || field('title') == null || questions.isEmpty) {
        throw const FormatException(
          'أدخل عنوان الاختبار والنتيجة وسؤالاً واحداً على الأقل.',
        );
      }
      final numbers = questions.map((q) => int.tryParse(q.number) ?? 0).toSet();
      if (numbers.length != questions.length ||
          numbers.any((n) => n < 1 || n > 32767)) {
        throw const FormatException('رقم كل سؤال بين 1 و32767 دون تكرار.');
      }
      data.addAll({
        'title': field('title'),
        'result': result,
        'questions': questions.map((q) => q.encode()).toList(),
      });
    } else {
      int numField(String key) => int.tryParse(fields[key] ?? '') ?? 0;
      final juz = numField('juzNumber'),
          start = numField('fromPage'),
          end = numField('toPage');
      if (juz < 1 || juz > 30 || start < 1 || end < start || end > 604) {
        throw const FormatException(
          'اختر جزءاً من 1 إلى 30 وصفحات مرتبة من 1 إلى 604.',
        );
      }
      data.addAll({'juzNumber': juz, 'fromPage': start, 'toPage': end});
    }
    if (kind == RecordKind.homework) {
      data.addAll({
        'description': field('description'),
        'dueDate': due?.toIso8601String().substring(0, 10),
      });
    } else {
      data['notes'] = field('notes');
      if (occurred != null) {
        data[kind.timeKey] = occurred!.toUtc().toIso8601String();
      }
      if (occurred == null && record != null) data[kind.timeKey] = record!.date;
      if (kind == RecordKind.revision) {
        data['revisionText'] = field('revisionText');
      }
      if (kind == RecordKind.recitation) {
        data.addAll({
          'memorizationText': field('memorizationText'),
          'recitationText': field('recitationText'),
        });
      }
    }
    return data;
  }

  Future<bool> submit({bool delete = false}) async {
    if (busy || review) return false;
    busy = true;
    error = null;
    notifyListeners();
    try {
      if (delete) {
        await repo.remove(record!);
      } else {
        await repo.save(record, payload());
      }
      return true;
    } on FormatException catch (e) {
      error = e.message;
    } catch (e) {
      review =
          e is ApiFailure &&
          (e.status == 409 ||
              e.status == null && !e.notSent ||
              (e.status ?? 0) >= 500);
      error = review
          ? 'تعذّر تأكيد التغيير. ارجع إلى القائمة وحدّثها قبل إعادة المحاولة.'
          : explain(e);
    } finally {
      busy = false;
      if (!_disposed) notifyListeners();
    }
    return false;
  }

  @override
  void dispose() {
    _disposed = true;
    super.dispose();
  }
}
