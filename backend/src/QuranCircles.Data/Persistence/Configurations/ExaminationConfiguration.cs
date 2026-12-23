using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Enrollments;
using QuranCircles.Data.Features.Examinations;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class ExaminationConfiguration : IEntityTypeConfiguration<Examination>
{
    public void Configure(EntityTypeBuilder<Examination> builder)
    {
        builder.ToTable("Examinations", table =>
        {
            table.HasCheckConstraint("CK_Examinations_Title", """
                length(btrim("Title")) > 0 AND length("Title") <= 200
                """);
            table.HasCheckConstraint("CK_Examinations_Result", "\"Result\" IN (1, 2)");
            table.HasCheckConstraint("CK_Examinations_Notes", """
                "Notes" IS NULL OR length("Notes") <= 10000
                """);
            table.HasCheckConstraint("CK_Examinations_Metadata", """
                (("UpdatedAt" IS NULL AND "UpdatedByUserId" IS NULL) OR
                 ("UpdatedAt" IS NOT NULL AND "UpdatedByUserId" IS NOT NULL AND "UpdatedAt" >= "CreatedAt")) AND
                (("DeletedAt" IS NULL AND "DeletedByUserId" IS NULL) OR
                 ("DeletedAt" IS NOT NULL AND "DeletedByUserId" IS NOT NULL AND "DeletedAt" >= "CreatedAt")) AND
                "ExaminationAt" <= COALESCE("UpdatedAt", "CreatedAt")
                """);
        });
        builder.Property(e => e.Title).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Result).HasConversion<short>();
        builder.Property(e => e.Version).IsRowVersion();
        builder.HasIndex(e => new { e.StudentEnrollmentId, e.ExaminationAt, e.Id }).HasFilter("\"DeletedAt\" IS NULL");
        builder.HasIndex(e => new { e.CircleTeacherId, e.ExaminationAt, e.Id }).HasFilter("\"DeletedAt\" IS NULL");
        builder.HasOne<StudentEnrollment>().WithMany().HasForeignKey(e => new { e.StudentEnrollmentId, e.CircleId })
            .HasPrincipalKey(n => new { n.Id, n.CircleId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CircleTeacherAssignment>().WithMany().HasForeignKey(e => new { e.CircleTeacherId, e.CircleId })
            .HasPrincipalKey(a => new { a.Id, a.CircleId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.DeletedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
