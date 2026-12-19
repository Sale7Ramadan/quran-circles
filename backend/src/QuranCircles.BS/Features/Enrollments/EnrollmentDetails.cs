namespace QuranCircles.BS.Features.Enrollments;

public sealed record EnrollmentDetails(Guid Id, Guid StudentId, Guid MembershipId, Guid MosqueId, string MosqueName,
    Guid CircleId, string CircleName, bool IsCircleActive, bool IsMosqueActive, DateTime EnrolledAt, DateTime? EndedAt);
