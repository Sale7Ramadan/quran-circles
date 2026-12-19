using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Teachers;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class CircleTeacherAssignmentConfiguration : IEntityTypeConfiguration<CircleTeacherAssignment>
{
    public void Configure(EntityTypeBuilder<CircleTeacherAssignment> builder)
    {
        builder.ToTable("CircleTeachers", t => t.HasCheckConstraint("CK_CircleTeachers_End",
            "\"EndedAt\" IS NULL OR \"EndedAt\" >= \"AssignedAt\""));
        builder.Property(a => a.Version).IsRowVersion();
        builder.HasAlternateKey(a => new { a.Id, a.CircleId });
        builder.HasIndex(a => a.CircleId).IsUnique().HasFilter("\"EndedAt\" IS NULL");
        builder.HasIndex(a => new { a.TeacherMosqueId, a.EndedAt });
        builder.HasOne<Circle>().WithMany().HasForeignKey(a => new { a.CircleId, a.MosqueId })
            .HasPrincipalKey(c => new { c.Id, c.MosqueId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TeacherMosqueMembership>().WithMany().HasForeignKey(a => new { a.TeacherMosqueId, a.MosqueId })
            .HasPrincipalKey(m => new { m.Id, m.MosqueId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.AssignedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
