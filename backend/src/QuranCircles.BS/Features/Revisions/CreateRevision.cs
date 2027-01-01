namespace QuranCircles.BS.Features.Revisions;

public sealed record CreateRevision(short JuzNumber, short FromPage, short ToPage,
    DateTimeOffset? RevisionAt, string? RevisionText, string? Notes, short? Rating);
