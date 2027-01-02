import 'package:dio/dio.dart';

import '../../../shared/load_model.dart';
import '../models/daily_prayer_times.dart';
import '../repositories/prayer_times_repository.dart';
import '../services/prayer_location.dart';

class PrayerTimesModel extends LoadModel<DailyPrayerTimes> {
  PrayerTimesModel(this._repository, this._location) : super.custom();

  final PrayerTimesRepository _repository;
  final PrayerLocation _location;
  bool _initialized = false;
  bool _resolveLocation = true;
  bool _retryLocation = false;
  String? _selection;
  String? governorate;
  bool locationUnavailable = false;

  Future<void> select(String? code) async {
    if (disposed) return;
    _initialized = true;
    _selection = code;
    governorate = code;
    _resolveLocation = code == null;
    _retryLocation = code == null;
    locationUnavailable = false;
    final save = _location.saveGovernorate(code);
    await load();
    await save;
  }

  @override
  Future<DailyPrayerTimes> fetch(CancelToken cancel) async {
    if (!_initialized) {
      final saved = await _location.savedGovernorate();
      if (cancel.isCancelled) throw cancel.cancelError!;
      _initialized = true;
      if (prayerGovernorates.containsKey(saved)) {
        _selection = saved;
        _resolveLocation = false;
      }
    }
    if (_resolveLocation) {
      final detected = await _location.locate(retry: _retryLocation);
      if (cancel.isCancelled) throw cancel.cancelError!;
      _resolveLocation = false;
      locationUnavailable = detected == null;
      governorate = detected ?? 'RA';
    } else {
      governorate = _selection ?? governorate ?? 'RA';
    }
    return _repository.today(governorate!, cancel);
  }
}
