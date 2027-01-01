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
  bool saving = false, review = false;
  bool get dirty => value?.rows.items.any((row) => row.edited) == true;
  bool get canSave => value?.changes.isNotEmpty == true;
  String? feedback;
  @override
  Future<Board> fetch(CancelToken cancel) =>
      repo.board(day(date), page, cancel);
  void move(int target, {DateTime? selected}) {
    if (saving) return;
    feedback = null;
    review = false;
    page = target;
    date = selected ?? date;
    load();
  }

  void mark(AttendanceRow row, int? status, String notes) {
    if (!row.writable || saving || review) return;
    row.status = status;
    row.notes = notes;
    feedback = null;
    notifyListeners();
  }

  Future<void> submit({AttendanceRow? delete}) async {
    if (saving || review || busy || value?.writable != true || disposed) return;
    if (delete == null && !canSave) return;
    saving = true;
    feedback = null;
    notifyListeners();
    try {
      if (delete != null) {
        await repo.delete(delete);
      } else {
        await repo.save(day(date), value!);
      }
      await load();
      feedback = delete == null ? 'تم حفظ الحضور' : 'تم حذف تسجيل الحضور';
    } catch (e) {
      review =
          e is ApiFailure &&
          (e.status == 409 ||
              e.status == null && !e.notSent ||
              (e.status ?? 0) >= 500);
      feedback = review
          ? 'حدّث الحضور لتتأكد من اللي انحفظ قبل ما تحاول مرة تانية.'
          : explain(e);
    } finally {
      saving = false;
      if (!disposed) notifyListeners();
    }
  }
}
