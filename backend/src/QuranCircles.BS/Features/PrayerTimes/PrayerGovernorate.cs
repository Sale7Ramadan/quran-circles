namespace QuranCircles.BS.Features.PrayerTimes;

public sealed record PrayerGovernorate(string Code, string Name, double Latitude, double Longitude)
{
    private static readonly Dictionary<string, PrayerGovernorate> ByCode = new[]
    {
        new PrayerGovernorate("DI", "دمشق", 33.51381, 36.27653),
        new PrayerGovernorate("RD", "ريف دمشق", 33.428, 36.226),
        new PrayerGovernorate("HL", "حلب", 36.20124, 37.16117),
        new PrayerGovernorate("HI", "حمص", 34.72682, 36.72339),
        new PrayerGovernorate("HM", "حماة", 35.13179, 36.75783),
        new PrayerGovernorate("LA", "اللاذقية", 35.53168, 35.79011),
        new PrayerGovernorate("ID", "إدلب", 35.93062, 36.63393),
        new PrayerGovernorate("HA", "الحسكة", 36.50237, 40.74772),
        new PrayerGovernorate("DY", "دير الزور", 35.33588, 40.14084),
        new PrayerGovernorate("TA", "طرطوس", 34.88902, 35.88659),
        new PrayerGovernorate("RA", "الرقة", 35.95283, 39.00788),
        new PrayerGovernorate("DR", "درعا", 32.61889, 36.10213),
        new PrayerGovernorate("SU", "السويداء", 32.70896, 36.56951),
        new PrayerGovernorate("QU", "القنيطرة", 33.1263, 35.82461),
    }.ToDictionary(region => region.Code, StringComparer.OrdinalIgnoreCase);

    public static IEnumerable<PrayerGovernorate> All => ByCode.Values;
    public static PrayerGovernorate? Find(string code) => ByCode.GetValueOrDefault(code);
}
