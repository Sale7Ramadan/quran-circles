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
    initialStatus = original ?? (writable ? 1 : null);
    status = initialStatus;
  }
  final String student, name, originalNotes;
  final String? id;
  final int? version, original;
  final bool writable;
  late final int? initialStatus;
  int? status;
  String notes;
  bool get changed =>
      writable &&
      status != null &&
      (status != original || notes != originalNotes);
  bool get edited =>
      writable && (status != initialStatus || notes != originalNotes);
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
      reason = j['writeBlockedReason'],
      start = j['startTime'],
      end = j['endTime'];
  final PageData<AttendanceRow> rows;
  final bool writable;
  final String? reason, start, end;
  bool get hasEdits => rows.items.any((row) => row.edited);
  bool get hasChanges => rows.items.any((row) => row.changed);

  ({int present, int absent, int excused, int unmarked}) get counts {
    var present = 0, absent = 0, excused = 0, unmarked = 0;
    for (final row in rows.items) {
      switch (row.status) {
        case 1:
          present++;
        case 2:
          absent++;
        case 3:
          excused++;
        default:
          unmarked++;
      }
    }
    return (
      present: present,
      absent: absent,
      excused: excused,
      unmarked: unmarked,
    );
  }

  List<Json> get changes => [
    if (writable)
      for (final row in rows.items)
        if (row.changed) row.change,
  ];
}
