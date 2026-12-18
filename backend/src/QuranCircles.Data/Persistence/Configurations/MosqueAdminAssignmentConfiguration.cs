using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.MosqueAdmins;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class MosqueAdminAssignmentConfiguration : IEntityTypeConfiguration<MosqueAdminAssignment>
{
    public void Configure(EntityTypeBuilder<MosqueAdminAssignment> builder)
    {
        builder.ToTable("MosqueAdmins", table =>
            table.HasCheckConstraint("CK_MosqueAdmins_EndedAt", """
                "EndedAt" IS NULL OR "EndedAt" >= "AssignedAt"
                """));

        builder.HasIndex(x => new { x.MosqueId, x.UserId })
            .IsUnique()
            .HasFilter("\"EndedAt\" IS NULL");
        builder.HasIndex(x => new { x.UserId, x.MosqueId })
            .HasFilter("\"EndedAt\" IS NULL");

        builder.HasOne<Mosque>().WithMany()
            .HasForeignKey(x => x.MosqueId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany()
            .HasForeignKey(x => x.AssignedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
