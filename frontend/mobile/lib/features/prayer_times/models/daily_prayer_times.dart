import '../../../core/network/session_api.dart';

class PrayerMoment {
  PrayerMoment.from(String value)
    : hour = int.parse(value.substring(0, 2)),
      minute = int.parse(value.substring(3, 5));

  final int hour, minute;
}

class DailyPrayerTimes {
  DailyPrayerTimes.from(Json json)
    : city = json['city'] as String,
      date = DateTime.parse(json['date'] as String),
      fajr = PrayerMoment.from(json['fajr'] as String),
      sunrise = PrayerMoment.from(json['sunrise'] as String),
      dhuhr = PrayerMoment.from(json['dhuhr'] as String),
      asr = PrayerMoment.from(json['asr'] as String),
      maghrib = PrayerMoment.from(json['maghrib'] as String),
      isha = PrayerMoment.from(json['isha'] as String);

  final String city;
  final DateTime date;
  final PrayerMoment fajr, sunrise, dhuhr, asr, maghrib, isha;
}
