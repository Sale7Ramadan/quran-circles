import 'package:dio/dio.dart';

import '../../../core/network/api_client.dart';
import '../../../core/network/session_api.dart';

class PrayerTimesApi {
  PrayerTimesApi(this._client);
  final ApiClient _client;

  Future<Json> today(String governorate, CancelToken cancel) async {
    try {
      return await _client.send(
            'GET',
            'prayer-times/today',
            query: {'governorate': governorate},
            cancel: cancel,
          )
          as Json;
    } on ApiFailure catch (error) {
      if (error.status != 503) rethrow;
      throw const ApiFailure(
        'مواقيت الصلاة غير متاحة الآن. حاول مجدداً بعد قليل.',
        status: 503,
      );
    }
  }
}
