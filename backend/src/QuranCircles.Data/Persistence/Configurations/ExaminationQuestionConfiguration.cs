using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranCircles.Data.Features.Examinations;

namespace QuranCircles.Data.Persistence.Configurations;

internal sealed class ExaminationQuestionConfiguration : IEntityTypeConfiguration<ExaminationQuestion>
{
    public void Configure(EntityTypeBuilder<ExaminationQuestion> builder)
    {
        builder.ToTable("ExaminationQuestions", table =>
        {
            table.HasCheckConstraint("CK_ExaminationQuestions_Number", "\"QuestionNumber\" >= 1");
            table.HasCheckConstraint("CK_ExaminationQuestions_Text", """
                ("QuestionText" IS NULL OR length("QuestionText") <= 10000) AND
                ("Notes" IS NULL OR length("Notes") <= 10000)
                """);
            table.HasCheckConstraint("CK_ExaminationQuestions_Scores", """
                (("MaxScore" IS NULL AND "ObtainedScore" IS NULL) OR
                 ("MaxScore" IS NOT NULL AND "ObtainedScore" IS NOT NULL AND
                  "MaxScore" > 0 AND "ObtainedScore" >= 0 AND "ObtainedScore" <= "MaxScore"))
                """);
        });
        builder.Property(q => q.MaxScore).HasPrecision(8, 2);
        builder.Property(q => q.ObtainedScore).HasPrecision(8, 2);
        builder.HasIndex(q => new { q.ExaminationId, q.QuestionNumber }).IsUnique();
        builder.HasOne<Examination>().WithMany().HasForeignKey(q => q.ExaminationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
