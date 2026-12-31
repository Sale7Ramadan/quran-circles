using System.Globalization;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Attendance;
using QuranCircles.BS.Features.Audit.Models;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Audit.Models;

namespace QuranCircles.BS.Features.Audit;

public sealed class AuditReadService(IAuditRepository repository, ICurrentUser current, AttendanceTime time)
{
    private AuditScope Scope(Guid? mosqueId)
    {
        var actor = current.Session;
        return actor.Role switch
        {
            "SuperAdmin" => new(mosqueId, null),
            "MosqueAdmin" when mosqueId.HasValue => new(mosqueId, actor.UserId),
            _ => throw new AccountException(AccountError.Forbidden)
        };
    }

    public async Task<AuditPage> ListAsync(Guid? mosqueId, AuditFilter f, CancellationToken ct)
    {
        var scope = Scope(mosqueId);
        if (f.Page < 1 || f.PageSize is < 1 or > 100 || (long)f.Page * f.PageSize > int.MaxValue ||
            f.FromDate > f.ToDate || f.ToDate == DateOnly.MaxValue || f.FromDate?.Year < 1900 || f.ToDate?.Year < 1900 ||
            f.UserId == Guid.Empty || f.StudentId == Guid.Empty || f.ActorName?.Length > 256 ||
            f.StudentName?.Length > 200 || f.EntityType?.Length > 100 || f.EntityId?.Length > 100 ||
            (f.Action.HasValue && !Enum.IsDefined((AuditAction)f.Action.Value)))
            throw new AccountException(AccountError.InvalidInput, "تحقق من فلاتر سجل التدقيق.");
        static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        var query = new AuditQuery(scope, f.UserId, f.StudentId, Clean(f.ActorName), Clean(f.StudentName),
            (AuditAction?)f.Action, Clean(f.EntityType), Clean(f.EntityId),
            f.FromDate is { } from ? time.Instant(from, TimeOnly.MinValue) : null,
            f.ToDate is { } to ? time.Instant(to.AddDays(1), TimeOnly.MinValue) : null,
            (f.Page - 1) * f.PageSize, f.PageSize);
        var result = await repository.ListAsync(query, ct) ?? throw Missing();
        return new(result.Items.Select(Summary).ToArray(), result.Total, f.Page, f.PageSize);
    }

    public async Task<AuditDetails> GetAsync(Guid? mosqueId, long id, CancellationToken ct)
    {
        var row = await repository.FindAsync(Scope(mosqueId), id, ct) ?? throw Missing();
        return new(Summary(row), AuditContract.Read(row.Action, row.OldValues), AuditContract.Read(row.Action, row.NewValues));
    }

    private static AuditSummary Summary(AuditEntry x) => new(x.Id.ToString(CultureInfo.InvariantCulture),
        x.UserId, x.ActorName, x.StudentId, x.StudentName, x.MosqueId, x.MosqueName, (short)x.Action,
        x.EntityType, x.EntityId, x.CreatedAt);

    private static AccountException Missing() => new(AccountError.Missing, "سجل التدقيق غير متاح.");
}
