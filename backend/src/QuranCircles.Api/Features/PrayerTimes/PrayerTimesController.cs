using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.PrayerTimes;

namespace QuranCircles.Api.Features.PrayerTimes;

[ApiController, AllowAnonymous, Route("api/v1/prayer-times")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PrayerTimesController(PrayerTimesService prayerTimes) : ControllerBase
{
    [HttpGet("today")]
    [ProducesResponseType<TodayPrayerTimes>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<TodayPrayerTimes>> Today([FromQuery] string? governorate, CancellationToken ct)
    {
        var region = governorate is null ? prayerTimes.DefaultGovernorate : PrayerGovernorate.Find(governorate);
        if (region is null)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "اختر محافظة سورية من القائمة.");
        var times = await prayerTimes.TodayAsync(region, ct);
        if (times is null)
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "مواقيت الصلاة غير متاحة الآن.");
        return new TodayPrayerTimes(times.City, times.Date, times.Fajr, times.Sunrise,
            times.Dhuhr, times.Asr, times.Maghrib, times.Isha);
    }
}

public sealed record TodayPrayerTimes(string City, DateOnly Date, TimeOnly Fajr,
    TimeOnly Sunrise, TimeOnly Dhuhr, TimeOnly Asr, TimeOnly Maghrib, TimeOnly Isha);
