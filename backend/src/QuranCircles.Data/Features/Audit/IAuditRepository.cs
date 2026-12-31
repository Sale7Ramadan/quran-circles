using QuranCircles.Data.Features.Audit.Models;

namespace QuranCircles.Data.Features.Audit;

public interface IAuditRepository
{
    void Append(AuditLog entry);
    Task<AuditResults?> ListAsync(AuditQuery query, CancellationToken ct);
    Task<AuditEntry?> FindAsync(AuditScope scope, long id, CancellationToken ct);
}
