using Microsoft.AspNetCore.Antiforgery;
using QuranCircles.BS.Features.Accounts;

namespace QuranCircles.Api.Authentication;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class CookieOperationAttribute : Attribute;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class IssueCsrfAttribute : Attribute;

internal sealed class ClientProtection(RequestDelegate next, IConfiguration config)
{
    public const string RefreshCookie = "__Secure-QuranCircles.Refresh";
    public const string CsrfTokenItem = "QuranCircles.CsrfToken";

    public static bool IsAndroid(HttpRequest request) => request.Headers["X-Client"] == "Android";

    public static CookieOptions RefreshOptions(DateTimeOffset? expires = null) => new()
    {
        Secure = true, HttpOnly = true, SameSite = SameSiteMode.Strict, Path = "/api/v1/auth", Expires = expires
    };

    // Run before bearer authentication so CSRF and its cookie share the same anonymous identity
    // across login, bearer renewal and logout.
    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        var request = context.Request;
        if (!request.IsHttps) throw new AccountException(AccountError.Forbidden);
        var metadata = context.GetEndpoint()?.Metadata;
        var issue = metadata?.GetMetadata<IssueCsrfAttribute>() != null;
        var sensitive = metadata?.GetMetadata<CookieOperationAttribute>() != null;
        if (!(issue || sensitive))
        {
            await next(context);
            return;
        }

        var headers = request.Headers;
        var origin = headers.Origin.ToString();
        var allowed = config["Auth:WebOrigin"] ?? "";
        bool browser = headers.ContainsKey("Origin") || headers.ContainsKey("Referer")
            || headers.ContainsKey("Cookie") || headers.Keys.Any(k => k.StartsWith("Sec-Fetch-", StringComparison.OrdinalIgnoreCase));

        if (IsAndroid(request))
        {
            if (browser || issue) throw new AccountException(AccountError.Forbidden);
        }
        else
        {
            if (headers.ContainsKey("X-Client") || allowed.Length == 0 ||
                (headers.ContainsKey("Sec-Fetch-Site") && headers["Sec-Fetch-Site"] != "same-origin") ||
                ((!issue || headers.ContainsKey("Origin")) && !string.Equals(origin, allowed, StringComparison.OrdinalIgnoreCase)))
                throw new AccountException(AccountError.Forbidden);

            if (issue)
                context.Items[CsrfTokenItem] = antiforgery.GetAndStoreTokens(context).RequestToken!;
            else if (!await antiforgery.IsRequestValidAsync(context))
                throw new AccountException(AccountError.Forbidden);
        }
        await next(context);
    }
}
