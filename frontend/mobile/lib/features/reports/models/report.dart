import '../../../core/network/session_api.dart';

class StudyReport {
  StudyReport(Json json)
    : title = json['title'],
      from = json['from'],
      to = json['to'],
      note = json['note'],
      page = json['page'],
      pages = json['totalPages'],
      metrics = [
        for (final m in json['metrics']) '${m["label"]} ${m["value"]}',
      ],
      columns = List<String>.from(json['columns']),
      ids = [for (final row in json['items']) row['id'] as String],
      rows = [
        for (final row in json['items']) List<Object?>.from(row['cells']),
      ];
  final String title, from, to;
  final String? note;
  final List<String> metrics, columns, ids;
  final List<List<Object?>> rows;
  final int page, pages;
}
