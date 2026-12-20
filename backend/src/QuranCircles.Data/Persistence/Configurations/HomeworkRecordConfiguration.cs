using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Enrollments;
using QuranCircles.Data.Features.Homeworks;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class HomeworkRecordConfiguration : IEntityTypeConfiguration<HomeworkRecord>
{
    public void Configure(EntityTypeBuilder<HomeworkRecord> builder)
    {
        builder.ToTable("HomeworkRecords", table =>
        {
            table.HasCheckConstraint("CK_HomeworkRecords_Range", """
                "JuzNumber" BETWEEN 1 AND 30 AND "FromPage" >= 1 AND "ToPage" >= "FromPage" AND "ToPage" <= 604
                """);
            table.HasCheckConstraint("CK_HomeworkRecords_Text", """
                ("Description" IS NULL OR length("Description") <= 10000)
                """);
            table.HasCheckConstraint("CK_HomeworkRecords_Metadata", """
                (("UpdatedAt" IS NULL AND "UpdatedByUserId" IS NULL) OR
                 ("UpdatedAt" IS NOT NULL AND "UpdatedByUserId" IS NOT NULL AND "UpdatedAt" >= "CreatedAt")) AND
                (("DeletedAt" IS NULL AND "DeletedByUserId" IS NULL) OR
                 ("DeletedAt" IS NOT NULL AND "DeletedByUserId" IS NOT NULL AND "DeletedAt" >= "CreatedAt"))
                """);
        });
        builder.Property(r => r.Version).IsRowVersion();
        builder.HasIndex(r => new { r.StudentEnrollmentId, r.CreatedAt, r.Id }).HasFilter("\"DeletedAt\" IS NULL");
        builder.HasIndex(r => new { r.CircleTeacherId, r.CreatedAt, r.Id }).HasFilter("\"DeletedAt\" IS NULL");
        builder.HasOne<StudentEnrollment>().WithMany().HasForeignKey(r => new { r.StudentEnrollmentId, r.CircleId })
            .HasPrincipalKey(e => new { e.Id, e.CircleId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CircleTeacherAssignment>().WithMany().HasForeignKey(r => new { r.CircleTeacherId, r.CircleId })
            .HasPrincipalKey(a => new { a.Id, a.CircleId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.DeletedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
