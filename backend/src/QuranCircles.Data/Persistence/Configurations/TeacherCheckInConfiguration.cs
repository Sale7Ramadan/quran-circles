using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.TeacherAttendance;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class TeacherCheckInConfiguration : IEntityTypeConfiguration<TeacherCheckIn>
{
    public void Configure(EntityTypeBuilder<TeacherCheckIn> builder)
    {
        builder.ToTable("TeacherCheckIns", table =>
            table.HasCheckConstraint("CK_TeacherCheckIns_Topic", """char_length(btrim("LessonTopic")) BETWEEN 1 AND 300"""));
        builder.Property(x => x.LessonTopic).HasMaxLength(300).IsRequired();
        builder.HasIndex(x => new { x.CircleId, x.Date }).IsUnique();
        builder.HasOne<CircleTeacherAssignment>().WithMany()
            .HasForeignKey(x => new { x.CircleTeacherId, x.CircleId })
            .HasPrincipalKey(x => new { x.Id, x.CircleId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SubmittedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
