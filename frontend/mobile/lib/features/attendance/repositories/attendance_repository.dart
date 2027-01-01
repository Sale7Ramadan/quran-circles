import 'package:dio/dio.dart';
import '../models/board.dart';
import '../services/attendance_api.dart';

class AttendanceRepository {
  AttendanceRepository(this._api);
  final AttendanceApi _api;
  Future<Board> board(String date, int page, CancelToken ct) async =>
      Board.from(await _api.board(date, page, ct));
  Future<void> save(String date, Board board) async {
    final changes = board.changes;
    if (changes.isNotEmpty) await _api.save(date, changes);
  }

  Future<void> delete(AttendanceRow row) => _api.delete(row.id!, row.version!);
}
