namespace QuranCircles.Data.Features.Teachers.Models;

public sealed record TeacherMosqueItem(Guid MembershipId, Guid MosqueId, string MosqueName,
    bool IsMosqueActive, DateTime JoinedAt, DateTime? EndedAt);
