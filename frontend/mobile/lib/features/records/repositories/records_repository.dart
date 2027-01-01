import 'package:dio/dio.dart';
import '../../../core/network/session_api.dart';
import '../../../shared/load_model.dart';
import '../models/record.dart';
import '../services/records_api.dart';

class RecordsRepository {
  RecordsRepository(this._api);
  final RecordsApi _api;
  StudyRecord _parse(Json data) => StudyRecord(_api.kind, data, _api.learner);
  Future<PageData<StudyRecord>> list(int page, CancelToken ct) async =>
      PageData.parse(await _api.list(page, ct), _parse);
  Future<StudyRecord> one(String id, CancelToken ct) async =>
      _parse(await _api.one(id, ct));
  Future<String> attendanceSummary(CancelToken ct) async {
    final data = await _api.attendanceSummary(ct);
    return 'حضور ${data["present"]} · غياب ${data["absent"]} · بعذر ${data["excused"]}';
  }

  Future<StudyRecord?> save(StudyRecord? record, Json data) async {
    if (!_api.learner.canCreate ||
        record?.editable == false ||
        _api.kind == RecordKind.attendance) {
      throw StateError('read-only');
    }
    final response = await _api.save(record?.id, {
      ...data,
      if (record != null) 'version': record.data['version'],
    });
    return response == null ? null : _parse(response);
  }

  Future<void> remove(StudyRecord record) {
    if (!record.editable) throw StateError('read-only');
    return _api.remove(record.id, record.data['version']);
  }
}
