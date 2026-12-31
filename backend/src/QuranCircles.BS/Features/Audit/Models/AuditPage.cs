using System.Text.Json;

namespace QuranCircles.BS.Features.Audit.Models;

public sealed record AuditFilter(Guid? UserId, Guid? StudentId, string? ActorName, string? StudentName,
    short? Action, string? EntityType, string? EntityId, DateOnly? FromDate, DateOnly? ToDate, int Page, int PageSize);
public sealed record AuditSummary(string Id, Guid UserId, string? ActorName, Guid? StudentId, string? StudentName,
    Guid? MosqueId, string? MosqueName, short Action, string EntityType, string EntityId, DateTime CreatedAt);
public sealed record AuditDetails(AuditSummary Entry, JsonElement? OldValues, JsonElement? NewValues);
public sealed record AuditPage(AuditSummary[] Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}
