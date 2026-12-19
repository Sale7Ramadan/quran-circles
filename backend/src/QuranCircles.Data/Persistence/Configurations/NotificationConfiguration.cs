using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Features.Guardians;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications", table =>
        {
            table.HasCheckConstraint("CK_Notifications_Type", "\"Type\" BETWEEN 1 AND 14");
            table.HasCheckConstraint("CK_Notifications_Education", """
                "StudentId" IS NOT NULL AND "StudentGuardianId" IS NOT NULL
                AND "MosqueId" IS NOT NULL AND "EntityId" IS NOT NULL
                """);
            table.HasCheckConstraint("CK_Notifications_Content", """
                length(btrim("Title")) > 0 AND length(btrim("Body")) > 0
                """);
            table.HasCheckConstraint("CK_Notifications_ReadAt", """
                "ReadAt" IS NULL OR "ReadAt" >= "CreatedAt"
                """);
        });
        builder.Property(n => n.Title).HasMaxLength(200).IsRequired();
        builder.Property(n => n.Body).IsRequired();
        builder.HasAlternateKey(n => new { n.Id, n.RecipientUserId });
        builder.HasIndex(n => new { n.RecipientUserId, n.CreatedAt, n.Id });
        builder.HasIndex(n => new { n.RecipientUserId, n.CreatedAt, n.Id }, "IX_Notifications_Unread")
            .HasFilter("\"ReadAt\" IS NULL");
        builder.HasIndex(n => new { n.CreatedAt, n.Id });
        builder.HasIndex(n => n.StudentGuardianId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(n => n.RecipientUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(n => n.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentGuardianLink>().WithMany().HasForeignKey(n => n.StudentGuardianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Mosque>().WithMany().HasForeignKey(n => n.MosqueId).OnDelete(DeleteBehavior.Restrict);
    }
}
