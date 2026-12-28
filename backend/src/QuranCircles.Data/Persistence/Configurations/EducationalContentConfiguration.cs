using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Library;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class EducationalContentConfiguration : IEntityTypeConfiguration<EducationalContent>
{
    public void Configure(EntityTypeBuilder<EducationalContent> builder)
    {
        builder.ToTable("EducationalContents", table =>
        {
            table.HasCheckConstraint("CK_EducationalContents_Title", """btrim("Title") <> ''""");
            table.HasCheckConstraint("CK_EducationalContents_DisplayOrder", "\"DisplayOrder\" >= 0");
        });
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Version).IsRowVersion();
        builder.HasIndex(x => new { x.DisplayOrder, x.Id });
        builder.Property(x => x.CoverImagePath).HasMaxLength(500);
        builder.HasIndex(x => new { x.CategoryId, x.DisplayOrder, x.Id });
        builder.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
