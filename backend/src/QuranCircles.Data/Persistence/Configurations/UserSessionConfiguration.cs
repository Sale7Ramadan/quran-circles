using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("UserSessions", table =>
        {
            table.HasCheckConstraint("CK_UserSessions_Platform", """
                "Platform" IN (1, 2, 3)
                """);
            table.HasCheckConstraint("CK_UserSessions_Timestamps", """
                "ExpiresAt" > "CreatedAt" AND "LastUsedAt" >= "CreatedAt"
                AND ("RevokedAt" IS NULL OR "RevokedAt" >= "CreatedAt")
                """);
        });

        builder.Property(x => x.DeviceName).HasMaxLength(200);
        builder.Property(x => x.UserAgent).HasMaxLength(500);
        builder.Property(x => x.RevocationReason).HasMaxLength(200);

        // UserDevices will reference this pair to enforce session ownership.
        builder.HasAlternateKey(x => new { x.Id, x.UserId });
        builder.HasIndex(x => new { x.UserId, x.RevokedAt });

        builder.HasOne<ApplicationUser>().WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
