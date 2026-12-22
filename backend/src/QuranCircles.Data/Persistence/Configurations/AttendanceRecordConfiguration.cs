using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.Enrollments;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecords", table =>
        {
            table.HasCheckConstraint("CK_AttendanceRecords_Status", "\"Status\" IN (1, 2, 3)");
            table.HasCheckConstraint("CK_AttendanceRecords_Notes", "\"Notes\" IS NULL OR length(\"Notes\") <= 10000");
            table.HasCheckConstraint("CK_AttendanceRecords_Metadata", """
                (("UpdatedAt" IS NULL AND "UpdatedByUserId" IS NULL) OR
                 ("UpdatedAt" IS NOT NULL AND "UpdatedByUserId" IS NOT NULL AND "UpdatedAt" >= "CreatedAt")) AND
                (("DeletedAt" IS NULL AND "DeletedByUserId" IS NULL) OR
                 ("DeletedAt" IS NOT NULL AND "DeletedByUserId" IS NOT NULL AND "DeletedAt" >= "CreatedAt"))
                """);
        });
        builder.Property(r => r.Version).IsRowVersion();
        builder.HasIndex(r => new { r.CircleSessionId, r.StudentEnrollmentId }).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
        builder.HasIndex(r => new { r.StudentEnrollmentId, r.CircleSessionId }).HasFilter("\"DeletedAt\" IS NULL");
        builder.HasOne<CircleSession>().WithMany().HasForeignKey(r => new { r.CircleSessionId, r.CircleId })
            .HasPrincipalKey(s => new { s.Id, s.CircleId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentEnrollment>().WithMany().HasForeignKey(r => new { r.StudentEnrollmentId, r.CircleId })
            .HasPrincipalKey(e => new { e.Id, e.CircleId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.DeletedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
