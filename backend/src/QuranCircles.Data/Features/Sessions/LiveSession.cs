namespace QuranCircles.Data.Features.Sessions;

public sealed record LiveSession(Guid UserId, string UserName, string Role, Guid SessionId, SessionPlatform Platform);
