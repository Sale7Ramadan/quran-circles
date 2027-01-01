import 'package:dio/dio.dart';
import '../../../shared/load_model.dart';
import '../../../shared/dates.dart';
import '../../../core/network/api_client.dart';
import '../models/board.dart';
import '../repositories/attendance_repository.dart';

class AttendanceModel extends LoadModel<Board> {
  AttendanceModel(this.repo) : super.custom();
  final AttendanceRepository repo;
  DateTime date = damascusToday();
  int page = 1;
  bool saving = false, review = false, saved = false;
  bool get dirty => value?.hasEdits == true;
  bool get canSave => value?.hasChanges == true;
  String? feedback;
  @override
  Future<Board> fetch(CancelToken cancel) =>
      repo.board(day(date), page, cancel);
  void move(int target, {DateTime? selected}) {
    if (saving) return;
    feedback = null;
    saved = false;
    review = false;
    page = target;
    date = selected ?? date;
    load();
  }

  void mark(AttendanceRow row, int? status, String notes) {
    if (!row.writable || saving || review) return;
    row.status = status;
    row.notes = notes;
    saved = false;
    feedback = null;
    notifyListeners();
  }

  Future<void> submit({AttendanceRow? delete}) async {
    if (saving ||
        review ||
        busy ||
        value?.writable != true ||
        disposed ||
        (delete == null && !canSave)) {
      return;
    }
    saving = true;
    saved = false;
    feedback = null;
    notifyListeners();
    try {
      if (delete != null) {
        await repo.delete(delete);
      } else {
        await repo.save(day(date), value!);
      }
      await load();
      saved = delete == null;
      feedback = saved ? 'تم حفظ الحضور' : 'حُذف تسجيل الحضور';
    } catch (e) {
      review =
          e is ApiFailure &&
          (e.status == 409 ||
              e.status == null && !e.notSent ||
              (e.status ?? 0) >= 500);
      feedback = review
          ? 'راجع التغييرات، ثم أعد تحميل الحضور للتحقق من النتيجة.'
          : explain(e);
    } finally {
      saving = false;
      if (!disposed) notifyListeners();
    }
  }
}
