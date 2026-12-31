using System.Net;
using QuranCircles.BS.Features.Audit.Models;
using QuranCircles.Data.Features.Audit;

namespace QuranCircles.BS.Features.Audit;

public sealed class AuditService(IAuditRepository repository, TimeProvider clock)
{
    // Stage in the caller's transaction. Never commit from the audit service.
    internal void Append(Guid actor, Guid? mosqueId, AuditAction action, string entityType, string entityId,
        IPAddress? ip, AuditValues? before, AuditValues? after, Guid? studentId = null, string? studentName = null)
    {
        repository.Append(new AuditLog
        {
            UserId = actor, MosqueId = mosqueId, Action = action, EntityType = entityType, EntityId = entityId,
            StudentId = studentId, StudentName = studentName,
            OldValues = AuditContract.Write(action, before), NewValues = AuditContract.Write(action, after),
            CreatedAt = clock.GetUtcNow().UtcDateTime, IpAddress = ip
        });
    }
}
