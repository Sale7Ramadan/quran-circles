using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Guardians;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class StudentGuardianLinkConfiguration : IEntityTypeConfiguration<StudentGuardianLink>
{
    public void Configure(EntityTypeBuilder<StudentGuardianLink> builder)
    {
        builder.ToTable("StudentGuardians", table => table.HasCheckConstraint("CK_StudentGuardians_End", """
            "EndedAt" IS NULL OR "EndedAt" >= "LinkedAt"
            """));
        builder.Property(l => l.Version).IsRowVersion();
        builder.HasIndex(l => l.StudentId).IsUnique().HasFilter("\"EndedAt\" IS NULL");
        builder.HasIndex(l => new { l.GuardianId, l.EndedAt });
        builder.HasOne<Student>().WithMany().HasForeignKey(l => l.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Guardian>().WithMany().HasForeignKey(l => l.GuardianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(l => l.LinkedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
