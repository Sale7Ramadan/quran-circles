namespace QuranCircles.BS.Features.Circles;

public sealed record CircleTeacherDetails(Guid Id, Guid TeacherId, Guid TeacherMosqueId, string FullName,
    bool IsAccountActive, DateTime AssignedAt, DateTime? EndedAt);
