namespace QuranCircles.Data.Features.MosqueAdmins.Models;

public sealed record MosqueAdminAssignmentItem(Guid Id, Guid UserId, string UserName,
    bool IsAccountActive, DateTime AssignedAt);
