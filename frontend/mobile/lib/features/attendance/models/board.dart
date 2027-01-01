import '../../../core/network/session_api.dart';
import '../../../shared/load_model.dart';

class AttendanceRow {
  AttendanceRow.from(Json j, {required bool boardWritable})
    : student = j['studentId'],
      name = j['studentName'],
      id = j['recordId'],
      version = j['version'],
      original = j['status'],
      notes = j['notes'] ?? '',
      originalNotes = j['notes'] ?? '',
      writable =
          boardWritable && j['canWrite'] == true && j['isClosed'] != true {
    status = initialStatus;
  }
  final String student, name, originalNotes;
  final String? id;
  final int? version, original;
  final bool writable;
  int? status;
  String notes;
  int? get initialStatus => original ?? (writable ? 1 : null);
  bool get edited =>
      writable && (status != initialStatus || notes != originalNotes);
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
    : rows = PageData.parse(
        j['students'],
        (row) => AttendanceRow.from(row, boardWritable: j['canWrite'] == true),
      ),
      writable = j['canWrite'] == true,
      start = j['startTime'],
      end = j['endTime'];
  final PageData<AttendanceRow> rows;
  final bool writable;
  final String? start, end;
  List<Json> get changes => [
    if (writable)
      for (final row in rows.items)
        if (row.changed) row.change,
  ];
}
