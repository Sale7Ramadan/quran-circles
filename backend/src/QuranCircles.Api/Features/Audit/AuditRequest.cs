using QuranCircles.BS.Features.Audit.Models;

namespace QuranCircles.Api.Features.Audit;

public sealed class AuditRequest
{
    public Guid? UserId { get; init; }
    public Guid? StudentId { get; init; }
    public string? ActorName { get; init; }
    public string? StudentName { get; init; }
    public short? Action { get; init; }
    public string? EntityType { get; init; }
    public string? EntityId { get; init; }
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 30;

    public AuditFilter Filter() => new(UserId, StudentId, ActorName, StudentName, Action, EntityType, EntityId,
        FromDate, ToDate, Page, PageSize);
}
