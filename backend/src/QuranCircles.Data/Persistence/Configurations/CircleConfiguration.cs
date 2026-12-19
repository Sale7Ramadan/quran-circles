using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.CircleLevels;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class CircleConfiguration : IEntityTypeConfiguration<Circle>
{
    public void Configure(EntityTypeBuilder<Circle> builder)
    {
        builder.ToTable("Circles", table =>
        {
            table.HasCheckConstraint("CK_Circles_Name", "\"Name\" <> ''");
            table.HasCheckConstraint("CK_Circles_Gender", "\"Gender\" IN (1, 2)");
        });
        builder.Property(c => c.Name).HasMaxLength(150).IsRequired();
        builder.Property(c => c.Version).IsRowVersion();
        builder.HasIndex(c => new { c.MosqueId, c.Name }).IsUnique();
        builder.HasAlternateKey(c => new { c.Id, c.MosqueId });
        builder.HasOne<Mosque>().WithMany().HasForeignKey(c => c.MosqueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CircleLevel>().WithMany().HasForeignKey(c => new { c.LevelId, c.MosqueId })
            .HasPrincipalKey(l => new { l.Id, l.MosqueId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
