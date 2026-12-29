using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Library;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class EducationalAttachmentConfiguration : IEntityTypeConfiguration<EducationalAttachment>
{
    public void Configure(EntityTypeBuilder<EducationalAttachment> builder)
    {
        builder.ToTable("EducationalAttachments", table =>
        {
            table.HasCheckConstraint("CK_EducationalAttachments_Type", "\"FileType\" IN (1, 2)");
            table.HasCheckConstraint("CK_EducationalAttachments_Size", "\"FileSizeBytes\" > 0");
            table.HasCheckConstraint("CK_EducationalAttachments_Order", "\"DisplayOrder\" >= 0");
            table.HasCheckConstraint("CK_EducationalAttachments_Source", "octet_length(\"OriginalSha256\") = 32");
        });
        builder.Property(x => x.FilePath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.FileType).HasConversion<short>();
        builder.HasIndex(x => x.UploadId).IsUnique();
        builder.HasIndex(x => new { x.SectionId, x.DisplayOrder, x.Id });
        builder.HasOne<EducationalSection>().WithMany(x => x.Attachments)
            .HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.Cascade);
    }
}
