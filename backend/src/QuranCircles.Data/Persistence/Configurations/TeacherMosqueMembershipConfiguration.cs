using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Teachers;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class TeacherMosqueMembershipConfiguration : IEntityTypeConfiguration<TeacherMosqueMembership>
{
    public void Configure(EntityTypeBuilder<TeacherMosqueMembership> builder)
    {
        builder.ToTable("TeacherMosques", table => table.HasCheckConstraint("CK_TeacherMosques_End", """
            ("EndedAt" IS NULL AND "EndedByUserId" IS NULL) OR
            ("EndedAt" IS NOT NULL AND "EndedAt" >= "JoinedAt" AND "EndedByUserId" IS NOT NULL)
            """));
        builder.Property(m => m.Version).IsRowVersion();
        builder.HasAlternateKey(m => new { m.Id, m.MosqueId });
        builder.HasIndex(m => new { m.MosqueId, m.TeacherId }).IsUnique().HasFilter("\"EndedAt\" IS NULL");
        builder.HasIndex(m => new { m.TeacherId, m.MosqueId }).HasFilter("\"EndedAt\" IS NULL");
        builder.HasOne<Teacher>().WithMany().HasForeignKey(m => m.TeacherId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Mosque>().WithMany().HasForeignKey(m => m.MosqueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.JoinedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.EndedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
