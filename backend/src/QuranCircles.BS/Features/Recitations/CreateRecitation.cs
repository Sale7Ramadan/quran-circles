namespace QuranCircles.BS.Features.Recitations;

public sealed record CreateRecitation(short JuzNumber, short FromPage, short ToPage,
    DateTimeOffset? RecitationAt, string? MemorizationText, string? RecitationText, string? Notes);
