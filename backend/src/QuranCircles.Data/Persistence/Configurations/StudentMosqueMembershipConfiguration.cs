using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class StudentMosqueMembershipConfiguration : IEntityTypeConfiguration<StudentMosqueMembership>
{
    public void Configure(EntityTypeBuilder<StudentMosqueMembership> builder)
    {
        builder.ToTable("StudentMosques", table => table.HasCheckConstraint("CK_StudentMosques_Status", """
            ("Status" = 1 AND "EndedAt" IS NULL) OR
            ("Status" = 2 AND "EndedAt" IS NOT NULL AND "EndedAt" >= "JoinedAt")
            """));
        builder.Property(m => m.Status).HasConversion<short>();
        builder.Property(m => m.Version).IsRowVersion();
        builder.HasAlternateKey(m => new { m.Id, m.MosqueId });
        builder.HasIndex(m => m.StudentId).IsUnique().HasFilter("\"EndedAt\" IS NULL");
        builder.HasIndex(m => new { m.MosqueId, m.StudentId }).HasFilter("\"EndedAt\" IS NULL");
        builder.HasOne<Student>().WithMany().HasForeignKey(m => m.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Mosque>().WithMany().HasForeignKey(m => m.MosqueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
