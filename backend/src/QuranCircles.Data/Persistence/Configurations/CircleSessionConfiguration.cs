using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class CircleSessionConfiguration : IEntityTypeConfiguration<CircleSession>
{
    public void Configure(EntityTypeBuilder<CircleSession> builder)
    {
        builder.ToTable("CircleSessions", t => t.HasCheckConstraint("CK_CircleSessions_Time", "\"EndTime\" > \"StartTime\""));
        builder.HasAlternateKey(s => new { s.Id, s.CircleId });
        builder.HasIndex(s => new { s.CircleId, s.SessionDate }).IsUnique();
        builder.HasIndex(s => s.CircleTeacherId);
        builder.HasOne<Circle>().WithMany().HasForeignKey(s => s.CircleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CircleTeacherAssignment>().WithMany().HasForeignKey(s => new { s.CircleTeacherId, s.CircleId })
            .HasPrincipalKey(a => new { a.Id, a.CircleId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
