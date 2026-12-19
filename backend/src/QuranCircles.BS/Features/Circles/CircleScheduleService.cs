using System.Net;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Circles;

public sealed class CircleScheduleService(ICircleRepository circles, CircleAccess access, IUnitOfWork work)
{
    public async Task<CircleSchedulesResponse> GetAsync(Guid mosqueId, Guid id, CancellationToken ct)
    {
        var scope = access.Scope();
        var circle = await access.GetAsync(scope, mosqueId, id, ct);
        var schedules = await circles.SchedulesAsync(scope, mosqueId, id, false, ct);
        return new(circle.Version, schedules.Where(s => s.IsActive).Select(CircleMapping.Schedule).ToArray());
    }

    public Task<CircleSchedulesResponse> ReplaceAsync(Guid mosqueId, Guid id, uint version,
        IReadOnlyList<CircleScheduleInput> input, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var desired = Validate(input);
            var scope = await access.LockActorAsync(ct);
            await access.LockMosqueAsync(scope, mosqueId, ct);
            var circle = await access.LockAsync(scope, mosqueId, id, version, ct);
            var existing = await circles.SchedulesAsync(scope, mosqueId, id, true, ct);
            var old = existing.Select(s => new { s.DayOfWeek, s.StartTime, s.EndTime, s.IsActive }).ToArray();
            bool changed = existing.Count != desired.Count || existing.Any(s => !s.IsActive ||
                !desired.Contains(CircleMapping.Schedule(s)));
            if (changed)
            {
                var days = desired.Select(s => s.DayOfWeek).ToHashSet();
                circles.RemoveSchedules(existing.Where(s => !days.Contains(s.DayOfWeek)));
                foreach (var requested in desired)
                {
                    var row = existing.SingleOrDefault(s => s.DayOfWeek == requested.DayOfWeek);
                    if (row == null)
                        circles.AddSchedule(new CircleSchedule
                        {
                            Id = Guid.NewGuid(), CircleId = id, DayOfWeek = requested.DayOfWeek,
                            StartTime = requested.StartTime, EndTime = requested.EndTime, IsActive = true, CreatedAt = access.Now
                        });
                    else if (!row.IsActive || row.StartTime != requested.StartTime || row.EndTime != requested.EndTime)
                    {
                        row.StartTime = requested.StartTime; row.EndTime = requested.EndTime;
                        row.IsActive = true; row.UpdatedAt = access.Now;
                    }
                }
                access.Touch(circle, scope.UserId);
                if (desired.Count == 0) access.Pause(circle, scope.UserId, "SchedulesRemoved", ip);
                access.Append(scope.UserId, circle, AuditAction.CircleSchedulesChanged, ip,
                    new { schedules = old }, new { schedules = desired });
                await work.SaveChangesAsync(ct);
            }
            return new CircleSchedulesResponse(circle.Version, desired);
        }, ct);

    internal static IReadOnlyList<CircleScheduleInput> Validate(IReadOnlyList<CircleScheduleInput>? input)
    {
        if (input == null || input.Count > 7 || input.Any(s => s == null) ||
            input.Any(s => s.DayOfWeek is < 0 or > 6) || input.Select(s => s.DayOfWeek).Distinct().Count() != input.Count)
            throw new CircleException(CircleError.InvalidInput, "المواعيد تقبل موعداً واحداً لكل يوم من 0 إلى 6.");
        // PostgreSQL time stores microseconds. Normalize before validation and comparison.
        var normalized = input.Select(s => new CircleScheduleInput(s.DayOfWeek,
            new TimeOnly(s.StartTime.Ticks / 10 * 10), new TimeOnly(s.EndTime.Ticks / 10 * 10))).OrderBy(s => s.DayOfWeek).ToArray();
        if (normalized.Any(s => s.EndTime <= s.StartTime))
            throw new CircleException(CircleError.InvalidInput, "نهاية الموعد يجب أن تكون بعد بدايته ضمن اليوم نفسه.");
        return normalized;
    }
}
