using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuranCircles.Api.Authentication;
using QuranCircles.Api.Features.Accounts;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Sessions;

namespace QuranCircles.Api.Features.Auth;

[ApiController, Authorize, Route("api/v1/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(AuthService auth, SessionService sessions, AccountService accounts,
    ICurrentUser current, AccessTokens tokens) : ControllerBase
{
    private RequestClient Client => RequestClient.FromRequest(Request);

    [AllowAnonymous, HttpGet("csrf-token"), IssueCsrf, EnableRateLimiting(AccountLimits.Csrf)]
    public CsrfResponse Csrf() => new((string)HttpContext.Items[ClientProtection.CsrfTokenItem]!);

    [AllowAnonymous, HttpPost("login"), CookieOperation, EnableRateLimiting(AccountLimits.Login)]
    public async Task<TokenResponse> Login(LoginRequest request, CancellationToken ct)
    {
        var agent = Request.Headers.UserAgent.ToString();
        var client = new ClientInfo(Client.Platform, request.DeviceName, agent.Length <= 500 ? agent : null,
            HttpContext.Connection.RemoteIpAddress);
        return Respond(await auth.LoginAsync(request.UserName, request.Password, client, ct));
    }

    [AllowAnonymous, HttpPost("refresh"), CookieOperation, EnableRateLimiting(AccountLimits.Refresh)]
    public async Task<TokenResponse> Refresh([FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)]
        RefreshRequest? request, CancellationToken ct)
    {
        var client = Client;
        if (client.TokenTransport == RefreshTokenTransport.Cookie && request?.RefreshToken != null)
            throw new AccountException(AccountError.Forbidden);
        var value = client.TokenTransport == RefreshTokenTransport.Body
            ? request?.RefreshToken : Request.Cookies[ClientProtection.RefreshCookie];
        if (string.IsNullOrEmpty(value)) throw new AccountException(AccountError.Unauthorized);
        return Respond(await auth.RefreshAsync(value, client.Platform, ct));
    }

    [HttpGet("me")]
    public MeResponse Me()
    {
        var actor = current.Session;
        return new(actor.UserId, actor.UserName, actor.Role, actor.SessionId,
            actor.Role == Roles.SuperAdmin ? "global" : "self");
    }

    [HttpGet("sessions")]
    public Task<SessionInfo[]> Sessions(CancellationToken ct) => sessions.ListAsync(ct);

    [HttpPost("logout"), CookieOperation]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Logout(CancellationToken ct) => EndAsync(() => sessions.LogoutAsync(ct));

    [HttpPost("logout-all"), CookieOperation]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> LogoutAll(CancellationToken ct) => EndAsync(() => sessions.LogoutAllAsync(ct));

    [HttpPost("logout-others"), CookieOperation]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> LogoutOthers(CancellationToken ct) =>
        EndAsync(() => sessions.LogoutOthersAsync(ct), false);

    [HttpDelete("sessions/{id:guid}"), CookieOperation]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> DeleteSession(Guid id, CancellationToken ct) =>
        EndAsync(() => sessions.DeleteSessionAsync(id, ct), id == current.Session.SessionId);

    [HttpPost("change-password"), CookieOperation, EnableRateLimiting(AccountLimits.Change)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct) =>
        EndAsync(() => accounts.ChangePasswordAsync(request.CurrentPassword, request.NewPassword,
            HttpContext.Connection.RemoteIpAddress, ct));

    private async Task<IActionResult> EndAsync(Func<Task> execute, bool clear = true)
    {
        var client = Client;
        if (current.Session.Platform != client.Platform) throw new AccountException(AccountError.Forbidden);
        await execute();
        if (clear && client.TokenTransport == RefreshTokenTransport.Cookie)
            Response.Cookies.Delete(ClientProtection.RefreshCookie, ClientProtection.RefreshOptions());
        return NoContent();
    }

    private TokenResponse Respond(LoginResult result)
    {
        var access = tokens.Issue(result);
        var client = Client;
        if (client.TokenTransport == RefreshTokenTransport.Cookie)
            Response.Cookies.Append(ClientProtection.RefreshCookie, result.RefreshToken,
                ClientProtection.RefreshOptions(result.RefreshExpiresAt));
        return new TokenResponse
        {
            AccessToken = access.Value, ExpiresAt = access.ExpiresAt,
            RefreshToken = client.TokenTransport == RefreshTokenTransport.Body ? result.RefreshToken : null
        };
    }
}
