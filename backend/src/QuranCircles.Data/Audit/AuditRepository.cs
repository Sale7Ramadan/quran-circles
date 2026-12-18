using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Audit;

public interface IAuditRepository
{
    void Append(AuditLog entry);
}

internal sealed class AuditRepository(QuranCirclesDbContext db) : IAuditRepository
{
    public void Append(AuditLog entry) => db.AuditLogs.Add(entry);
}
