namespace QuranCircles.Data.Features.PrayerTimes;

public sealed record DailyPrayerTimes(
    string City, DateOnly Date, string TimeZone, TimeOnly Fajr, TimeOnly Sunrise,
    TimeOnly Dhuhr, TimeOnly Asr, TimeOnly Maghrib, TimeOnly Isha)
{
    public bool HasOrderedTimes => Fajr < Sunrise && Sunrise < Dhuhr && Dhuhr < Asr
        && Asr < Maghrib && Maghrib < Isha;
}

public sealed record PrayerTimesSnapshot(string Calculation, DailyPrayerTimes Times);
