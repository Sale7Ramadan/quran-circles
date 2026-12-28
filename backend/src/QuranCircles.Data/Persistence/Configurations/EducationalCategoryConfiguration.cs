using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Library;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class EducationalCategoryConfiguration : IEntityTypeConfiguration<EducationalCategory>
{
    public void Configure(EntityTypeBuilder<EducationalCategory> builder)
    {
        builder.ToTable("EducationalCategories", table =>
        {
            table.HasCheckConstraint("CK_EducationalCategories_Name", """btrim("Name") <> ''""");
            table.HasCheckConstraint("CK_EducationalCategories_DisplayOrder", "\"DisplayOrder\" >= 0");
        });
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Version).IsRowVersion();
        builder.HasIndex(x => new { x.DisplayOrder, x.Id });
        builder.Property(x => x.ImagePath).HasMaxLength(500);
    }
}
