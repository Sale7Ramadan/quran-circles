namespace QuranCircles.BS.Features.Auth;

public sealed record CurrentSession(Guid UserId, string UserName, string Role, Guid SessionId, ClientPlatform Platform);
