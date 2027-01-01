using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.EducationLevels;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students", table =>
        {
            table.HasCheckConstraint("CK_Students_Names", "\"FullName\" <> '' AND \"FatherName\" <> '' AND \"MotherName\" <> ''");
            table.HasCheckConstraint("CK_Students_Gender", "\"Gender\" IN (1, 2)");
            table.HasCheckConstraint("CK_Students_BirthYear", """
                "BirthYear" BETWEEN 1900 AND EXTRACT(YEAR FROM CURRENT_TIMESTAMP AT TIME ZONE 'UTC')::integer
                """);
        });
        builder.Property(s => s.FullName).HasMaxLength(200).IsRequired();
        builder.Property(s => s.FatherName).HasMaxLength(100).IsRequired();
        builder.Property(s => s.MotherName).HasMaxLength(100).IsRequired();
        builder.Property(s => s.Country).HasMaxLength(100);
        builder.Property(s => s.Governorate).HasMaxLength(50);
        builder.Property(s => s.Gender).HasConversion<short>();
        builder.Property(s => s.Version).IsRowVersion();
        builder.HasIndex(s => s.UserId).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<EducationLevel>().WithMany().HasForeignKey(s => s.EducationLevelId).OnDelete(DeleteBehavior.Restrict);
    }
}
