using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Audit;

internal sealed class AuditRepository(QuranCirclesDbContext db) : IAuditRepository
{
    public void Append(AuditLog entry) => db.AuditLogs.Add(entry);
}
