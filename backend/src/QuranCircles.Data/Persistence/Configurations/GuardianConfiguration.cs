using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Guardians;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class GuardianConfiguration : IEntityTypeConfiguration<Guardian>
{
    public void Configure(EntityTypeBuilder<Guardian> builder)
    {
        builder.ToTable("Guardians", table =>
            table.HasCheckConstraint("CK_Guardians_Name", "\"FullName\" <> ''"));
        builder.Property(g => g.FullName).HasMaxLength(200).IsRequired();
        builder.Property(g => g.Version).IsRowVersion();
        builder.HasIndex(g => g.UserId).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(g => g.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
