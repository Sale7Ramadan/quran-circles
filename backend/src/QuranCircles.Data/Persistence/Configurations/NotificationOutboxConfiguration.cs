using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Notifications;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class NotificationOutboxConfiguration : IEntityTypeConfiguration<NotificationOutbox>
{
    public void Configure(EntityTypeBuilder<NotificationOutbox> builder)
    {
        builder.ToTable("NotificationOutbox", table =>
        {
            table.HasCheckConstraint("CK_NotificationOutbox_Status", "\"Status\" BETWEEN 1 AND 5");
            table.HasCheckConstraint("CK_NotificationOutbox_AttemptCount", "\"AttemptCount\" >= 0");
            table.HasCheckConstraint("CK_NotificationOutbox_State", """
                ("Status" = 1 AND "NextAttemptAt" IS NOT NULL AND "ProcessedAt" IS NULL
                    AND "LeaseUntil" IS NULL AND "ClaimToken" IS NULL) OR
                ("Status" = 2 AND "NextAttemptAt" IS NULL AND "ProcessedAt" IS NULL
                    AND "LeaseUntil" IS NOT NULL AND "ClaimToken" IS NOT NULL) OR
                ("Status" IN (3, 4, 5) AND "NextAttemptAt" IS NULL AND "ProcessedAt" IS NOT NULL
                    AND "LeaseUntil" IS NULL AND "ClaimToken" IS NULL)
                """);
            table.HasCheckConstraint("CK_NotificationOutbox_Timestamps", """
                ("NextAttemptAt" IS NULL OR "NextAttemptAt" >= "CreatedAt") AND
                ("LeaseUntil" IS NULL OR "LeaseUntil" > "CreatedAt") AND
                ("ProcessedAt" IS NULL OR "ProcessedAt" >= "CreatedAt")
                """);
            table.HasCheckConstraint("CK_NotificationOutbox_Accepted", "\"Status\" <> 3 OR \"LastError\" IS NULL");
        });
        builder.HasIndex(o => new { o.NotificationId, o.UserDeviceId }).IsUnique();
        builder.HasIndex(o => new { o.NextAttemptAt, o.Id }).HasFilter("\"Status\" = 1");
        builder.HasIndex(o => new { o.LeaseUntil, o.Id }).HasFilter("\"Status\" = 2");
        builder.HasOne<Notification>().WithMany().HasForeignKey(o => new { o.NotificationId, o.RecipientUserId })
            .HasPrincipalKey(n => new { n.Id, n.RecipientUserId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDevice>().WithMany().HasForeignKey(o => new { o.UserDeviceId, o.RecipientUserId })
            .HasPrincipalKey(d => new { d.Id, d.UserId }).OnDelete(DeleteBehavior.Restrict);
    }
}
