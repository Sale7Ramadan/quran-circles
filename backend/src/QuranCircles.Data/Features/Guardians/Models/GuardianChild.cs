namespace QuranCircles.Data.Features.Guardians.Models;

public sealed record GuardianChild
{
    public Guid Id { get; init; }
    public Guid GuardianId { get; init; }
    public Guid GuardianUserId { get; init; }
    public Guid LinkId { get; init; }
    public DateTime LinkedAt { get; init; }
    public string FullName { get; init; } = "";
    public short Gender { get; init; }
    public short BirthYear { get; init; }
    public string? Country { get; init; }
    public string EducationLevelName { get; init; } = "";
    public Guid MosqueId { get; init; }
    public string MosqueName { get; init; } = "";
    public bool IsMosqueActive { get; init; }
    public Guid MembershipId { get; init; }
    public short Status { get; init; }
    public Guid? CircleId { get; init; }
    public string? CircleName { get; init; }
    public bool? IsCircleActive { get; init; }
}
