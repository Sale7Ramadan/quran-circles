namespace QuranCircles.Data.Features.Mosques;

public sealed class Mosque
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
    public string? LogoPath { get; set; }
    public bool IsActive { get; set; }
    public required DateTime CreatedAt { get; set; }
    public required Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public uint Version { get; set; }
}
