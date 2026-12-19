using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class UserDeviceConfiguration : IEntityTypeConfiguration<UserDevice>
{
    public void Configure(EntityTypeBuilder<UserDevice> builder)
    {
        builder.ToTable("UserDevices", table =>
        {
            table.HasCheckConstraint("CK_UserDevices_Registration", """
                ("IsActive" AND "FirebaseInstallationId" IS NOT NULL) OR
                (NOT "IsActive" AND "FirebaseInstallationId" IS NULL)
                """);
            table.HasCheckConstraint("CK_UserDevices_LastSeenAt", "\"LastSeenAt\" >= \"CreatedAt\"");
        });
        builder.Property(d => d.DeviceName).HasMaxLength(200);
        builder.HasAlternateKey(d => new { d.Id, d.UserId });
        builder.HasIndex(d => d.FirebaseInstallationId).IsUnique();
        builder.HasIndex(d => d.SessionId).IsUnique().HasFilter("\"IsActive\" = TRUE");
        builder.HasIndex(d => new { d.UserId, d.IsActive });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserSession>().WithMany().HasForeignKey(d => new { d.SessionId, d.UserId })
            .HasPrincipalKey(s => new { s.Id, s.UserId }).OnDelete(DeleteBehavior.Restrict);
    }
}
