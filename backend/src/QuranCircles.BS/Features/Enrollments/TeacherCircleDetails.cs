namespace QuranCircles.BS.Features.Enrollments;

public sealed record TeacherCircleDetails(Guid AssignmentId, Guid MembershipId, Guid CircleId, string CircleName,
    short Gender, Guid? LevelId, bool IsCircleActive, Guid MosqueId, string MosqueName, bool IsMosqueActive,
    DateTime AssignedAt, DateTime? EndedAt);
