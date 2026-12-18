using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.EducationLevels;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class EducationLevelConfiguration : IEntityTypeConfiguration<EducationLevel>
{
    public void Configure(EntityTypeBuilder<EducationLevel> builder)
    {
        builder.ToTable("EducationLevels", table =>
        {
            table.HasCheckConstraint("CK_EducationLevels_Name", "\"Name\" <> ''");
            table.HasCheckConstraint("CK_EducationLevels_DisplayOrder", "\"DisplayOrder\" >= 0");
        });
        // IDs 1..6 belong to the stable lookup seed.
        builder.Property(l => l.Id).UseIdentityByDefaultColumn().HasIdentityOptions(startValue: 7);
        builder.Property(l => l.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(l => l.Name).IsUnique();
        builder.Property(l => l.Version).IsRowVersion();

        var created = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc);
        string[] names = ["دون تعليم", "محو أمية", "ابتدائي", "إعدادي", "ثانوي", "جامعي"];
        builder.HasData(names.Select((name, index) => new EducationLevel
        {
            Id = index + 1, Name = name, DisplayOrder = index + 1, IsActive = true, CreatedAt = created
        }));
    }
}
