import 'package:dio/dio.dart';

import '../models/daily_prayer_times.dart';
import '../services/prayer_times_api.dart';

class PrayerTimesRepository {
  PrayerTimesRepository(this._api);
  final PrayerTimesApi _api;

  Future<DailyPrayerTimes> today(
    String governorate,
    CancelToken cancel,
  ) async => DailyPrayerTimes.from(await _api.today(governorate, cancel));
}
