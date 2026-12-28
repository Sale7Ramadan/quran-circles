using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Library;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class EducationalSectionConfiguration : IEntityTypeConfiguration<EducationalSection>
{
    public void Configure(EntityTypeBuilder<EducationalSection> builder)
    {
        builder.ToTable("EducationalSections", table =>
        {
            table.HasCheckConstraint("CK_EducationalSections_Title", """btrim("Title") <> ''""");
            table.HasCheckConstraint("CK_EducationalSections_DisplayOrder", "\"DisplayOrder\" >= 0");
        });
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Version).IsRowVersion();
        builder.HasIndex(x => new { x.ContentId, x.DisplayOrder, x.Id });
        builder.HasOne<EducationalContent>().WithMany().HasForeignKey(x => x.ContentId).OnDelete(DeleteBehavior.Cascade);
    }
}
