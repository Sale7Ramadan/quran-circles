namespace QuranCircles.Data.Features.MosqueAdmins;

public sealed record MosqueAdminAssignmentItem(Guid Id, Guid UserId, string UserName,
    bool IsAccountActive, DateTime AssignedAt);
