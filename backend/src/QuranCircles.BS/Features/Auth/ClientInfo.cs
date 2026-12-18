using System.Net;

namespace QuranCircles.BS.Features.Auth;

public sealed record ClientInfo(bool IsAndroid, string? DeviceName, string? UserAgent, IPAddress? Address);
