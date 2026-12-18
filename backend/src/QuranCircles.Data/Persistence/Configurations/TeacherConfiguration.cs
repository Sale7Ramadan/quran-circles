using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Teachers;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class TeacherConfiguration : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> builder)
    {
        builder.ToTable("Teachers", table =>
        {
            table.HasCheckConstraint("CK_Teachers_Name", "\"FullName\" <> ''");
            table.HasCheckConstraint("CK_Teachers_Gender", "\"Gender\" IN (1, 2)");
            table.HasCheckConstraint("CK_Teachers_Photo", "\"Gender\" = 1 OR \"ProfileImagePath\" IS NULL");
        });
        builder.Property(t => t.FullName).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Gender).HasConversion<short>();
        builder.Property(t => t.ProfileImagePath).HasMaxLength(500);
        builder.Property(t => t.Version).IsRowVersion();
        builder.HasIndex(t => t.UserId).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
