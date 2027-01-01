import '../../../core/network/session_api.dart';
import '../../../shared/load_model.dart';

class AttendanceRow {
  AttendanceRow.from(Json j)
    : student = j['studentId'],
      name = j['studentName'],
      id = j['recordId'],
      version = j['version'],
      original = j['status'],
      status = j['status'],
      notes = j['notes'] ?? '',
      originalNotes = j['notes'] ?? '',
      writable = j['canWrite'] == true && j['isClosed'] != true;
  final String student, name, originalNotes;
  final String? id;
  final int? version, original;
  final bool writable;
  int? status;
  String notes;
  bool get changed =>
      writable &&
      status != null &&
      (status != original || notes != originalNotes);
  Json get change => {
    'studentId': student,
    'status': status,
    if (notes != originalNotes)
      'notes': notes.trim().isEmpty ? null : notes.trim(),
    if (version != null) 'version': version,
  };
}

class Board {
  Board.from(Json j)
    : rows = PageData.parse(j['students'], AttendanceRow.from),
      writable = j['canWrite'] == true,
      reason = j['writeBlockedReason'],
      start = j['startTime'],
      end = j['endTime'];
  final PageData<AttendanceRow> rows;
  final bool writable;
  final String? reason, start, end;
  List<Json> get changes => [
    if (writable)
      for (final row in rows.items)
        if (row.changed) row.change,
  ];
}
