namespace QuranCircles.BS.Features.Teachers;

public sealed record TeacherMosqueDetails(Guid MembershipId, Guid MosqueId, string MosqueName,
    bool IsMosqueActive, DateTime JoinedAt, DateTime? EndedAt);
