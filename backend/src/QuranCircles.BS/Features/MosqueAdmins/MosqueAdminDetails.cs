namespace QuranCircles.BS.Features.MosqueAdmins;

public sealed record MosqueAdminDetails(Guid Id, string UserName, string? PhoneNumber,
    bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt, string? Version);
