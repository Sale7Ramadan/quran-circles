namespace QuranCircles.Data.Features.MosqueAdmins.Models;

public sealed record MosqueAdminAccount(Guid Id, string UserName, string? PhoneNumber,
    bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt, string? Version);
