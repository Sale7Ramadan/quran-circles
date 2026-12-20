namespace QuranCircles.Data.Features.Sessions.Models;

public sealed record LiveSession(Guid UserId, string UserName, string Role, Guid SessionId, SessionPlatform Platform);
