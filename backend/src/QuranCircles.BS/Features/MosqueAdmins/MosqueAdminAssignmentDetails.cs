namespace QuranCircles.BS.Features.MosqueAdmins;

public sealed record MosqueAdminAssignmentDetails(Guid Id, Guid UserId, string UserName,
    bool IsAccountActive, DateTime AssignedAt);
