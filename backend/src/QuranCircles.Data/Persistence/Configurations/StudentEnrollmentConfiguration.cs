using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Enrollments;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class StudentEnrollmentConfiguration : IEntityTypeConfiguration<StudentEnrollment>
{
    public void Configure(EntityTypeBuilder<StudentEnrollment> builder)
    {
        builder.ToTable("StudentEnrollments", table => table.HasCheckConstraint("CK_StudentEnrollments_End", """
            ("EndedAt" IS NULL AND "EndedByUserId" IS NULL) OR
            ("EndedAt" IS NOT NULL AND "EndedAt" >= "EnrolledAt" AND "EndedByUserId" IS NOT NULL)
            """));
        builder.Property(e => e.Version).IsRowVersion();
        builder.HasAlternateKey(e => new { e.Id, e.CircleId });
        builder.HasIndex(e => e.StudentMosqueId).IsUnique().HasFilter("\"EndedAt\" IS NULL");
        builder.HasIndex(e => new { e.CircleId, e.EndedAt });
        builder.HasOne<StudentMosqueMembership>().WithMany().HasForeignKey(e => new { e.StudentMosqueId, e.MosqueId })
            .HasPrincipalKey(m => new { m.Id, m.MosqueId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Circle>().WithMany().HasForeignKey(e => new { e.CircleId, e.MosqueId })
            .HasPrincipalKey(c => new { c.Id, c.MosqueId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.EnrolledByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.EndedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
