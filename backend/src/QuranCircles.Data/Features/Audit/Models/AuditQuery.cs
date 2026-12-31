namespace QuranCircles.Data.Features.Audit.Models;

public sealed record AuditScope(Guid? MosqueId, Guid? ManagerId);
public sealed record AuditQuery(AuditScope Scope, Guid? UserId, Guid? StudentId, string? ActorName,
    string? StudentName, AuditAction? Action, string? EntityType, string? EntityId,
    DateTime? FromUtc, DateTime? UntilUtc, int Offset, int Limit);
public sealed record AuditEntry(long Id, Guid UserId, string? ActorName, Guid? StudentId, string? StudentName,
    Guid? MosqueId, string? MosqueName, AuditAction Action, string EntityType, string EntityId, DateTime CreatedAt,
    string? OldValues, string? NewValues);
public sealed record AuditResults(int Total, AuditEntry[] Items);
