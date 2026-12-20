namespace QuranCircles.BS.Features.Education;

public sealed record StudentEducationSummary(Guid StudentId, Guid? MosqueId,
    EducationRecordTotals Recitations, EducationRecordTotals Revisions, HomeworkTotals Homeworks);
