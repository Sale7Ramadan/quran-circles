using System.Net;

namespace QuranCircles.BS.Features.Auth;

public sealed record ClientInfo(ClientPlatform Platform, string? DeviceName, string? UserAgent, IPAddress? Address);
