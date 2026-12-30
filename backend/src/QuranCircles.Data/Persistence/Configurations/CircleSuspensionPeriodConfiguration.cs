using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Circles;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class CircleSuspensionPeriodConfiguration : IEntityTypeConfiguration<CircleSuspensionPeriod>
{
    public void Configure(EntityTypeBuilder<CircleSuspensionPeriod> builder)
    {
        builder.ToTable("CircleSuspensionPeriods", t => t.HasCheckConstraint(
            "CK_CircleSuspensionPeriods_Range", "\"EndedAt\" IS NULL OR \"EndedAt\" >= \"StartedAt\""));
        builder.HasIndex(p => p.CircleId).IsUnique().HasFilter("\"EndedAt\" IS NULL");
        builder.HasIndex(p => new { p.CircleId, p.StartedAt });
        builder.HasOne<Circle>().WithMany().HasForeignKey(p => p.CircleId).OnDelete(DeleteBehavior.Cascade);
    }
}
