using QuranCircles.BS.Features.Auth;

namespace QuranCircles.Api.Authentication;

internal sealed record RequestClient(ClientPlatform Platform, RefreshTokenTransport TokenTransport)
{
    public static RequestClient FromRequest(HttpRequest request) =>
        request.Headers["X-Client"] == "Android"
            ? new(ClientPlatform.Android, RefreshTokenTransport.Body)
            : new(ClientPlatform.Web, RefreshTokenTransport.Cookie);
}
