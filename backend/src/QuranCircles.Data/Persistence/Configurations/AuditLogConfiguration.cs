using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs", table =>
        {
            table.HasCheckConstraint("CK_AuditLogs_Action", "\"Action\" IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75, 76, 77, 78, 79, 80, 81)");
        });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Mosque>().WithMany().HasForeignKey(x => x.MosqueId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.ActorName).HasMaxLength(256);
        builder.Property(x => x.StudentName).HasMaxLength(200);
        builder.HasIndex(x => new { x.StudentId, x.CreatedAt, x.Id });
        builder.HasIndex(x => new { x.UserId, x.CreatedAt, x.Id });
        builder.HasIndex(x => new { x.CreatedAt, x.Id });
        builder.Property(x => x.EntityType).HasMaxLength(100);
        builder.Property(x => x.EntityId).HasMaxLength(100);
        builder.Property(x => x.OldValues).HasColumnType("jsonb");
        builder.Property(x => x.NewValues).HasColumnType("jsonb");
        builder.HasIndex(x => new { x.MosqueId, x.CreatedAt, x.Id });
        builder.HasIndex(x => new { x.EntityType, x.EntityId });
    }
}
