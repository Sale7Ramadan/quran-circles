namespace QuranCircles.BS.Features.PrayerTimes;

public sealed class PrayerTimesOptions
{
    public const string Zone = "Asia/Damascus";
    public bool Enabled { get; init; }
    public string DefaultGovernorate { get; init; } = "RA";
    public int Method { get; init; } = 4;
    public int School { get; init; }
}
