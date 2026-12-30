using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Circles;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class CircleScheduleConfiguration : IEntityTypeConfiguration<CircleSchedule>
{
    public void Configure(EntityTypeBuilder<CircleSchedule> builder)
    {
        builder.ToTable("CircleSchedules", t =>
        {
            t.HasCheckConstraint("CK_CircleSchedules_Range",
                "\"IsActive\" = (\"ValidTo\" IS NULL) AND (\"ValidTo\" IS NULL OR \"ValidTo\" >= \"ValidFrom\")");
            t.HasCheckConstraint("CK_CircleSchedules_Day", "\"DayOfWeek\" BETWEEN 0 AND 6");
            t.HasCheckConstraint("CK_CircleSchedules_Time", "\"EndTime\" > \"StartTime\"");
        });
        builder.Property(s => s.Version).IsRowVersion();
        builder.HasIndex(s => new { s.CircleId, s.DayOfWeek }).IsUnique().HasFilter("\"ValidTo\" IS NULL");
        builder.HasIndex(s => new { s.CircleId, s.ValidFrom });
        builder.HasOne<Circle>().WithMany().HasForeignKey(s => s.CircleId).OnDelete(DeleteBehavior.Restrict);
    }
}
