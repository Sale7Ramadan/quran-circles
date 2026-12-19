using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.CircleLevels;
using QuranCircles.Data.Features.Mosques;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class CircleLevelConfiguration : IEntityTypeConfiguration<CircleLevel>
{
    public void Configure(EntityTypeBuilder<CircleLevel> builder)
    {
        builder.ToTable("CircleLevels", table =>
        {
            table.HasCheckConstraint("CK_CircleLevels_Name", "\"Name\" <> ''");
            table.HasCheckConstraint("CK_CircleLevels_DisplayOrder", "\"DisplayOrder\" >= 0");
        });
        builder.Property(l => l.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(l => new { l.MosqueId, l.Name }).IsUnique();
        builder.HasAlternateKey(l => new { l.Id, l.MosqueId });
        builder.Property(l => l.Version).IsRowVersion();
        builder.HasOne<Mosque>().WithMany().HasForeignKey(l => l.MosqueId).OnDelete(DeleteBehavior.Restrict);
    }
}
