using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using QuranCircles.BS.Features.Accounts;

namespace QuranCircles.Api.Authentication;

public sealed class AccessTokens
{
    private readonly string issuer;
    private readonly string audience;
    private readonly SymmetricSecurityKey active;
    private readonly SymmetricSecurityKey[] keys;
    private readonly TimeProvider clock;

    public AccessTokens(IConfiguration config, TimeProvider clock)
    {
        this.clock = clock;
        issuer = config["Auth:Issuer"] ?? "QuranCircles";
        audience = config["Auth:Audience"] ?? "QuranCircles.Clients";
        active = ReadKey(config["Auth:SigningKey"]);
        keys = config["Auth:PreviousSigningKey"] is { Length: > 0 } previous
            ? [active, ReadKey(previous)] : [active];
    }

    private static SymmetricSecurityKey ReadKey(string? encoded)
    {
        if (string.IsNullOrEmpty(encoded))
            throw new InvalidOperationException("Configure Auth:SigningKey outside the repository.");
        var bytes = Convert.FromBase64String(encoded);
        if (bytes.Length < 32) throw new InvalidOperationException("Signing keys must be at least 256 bits.");
        return new SymmetricSecurityKey(bytes) { KeyId = Convert.ToHexString(SHA256.HashData(bytes))[..16] };
    }

    public (string Value, DateTime ExpiresAt) Issue(LoginResult result)
    {
        var now = clock.GetUtcNow();
        var expires = now.UtcDateTime.AddMinutes(15);
        if (expires > result.RefreshExpiresAt) expires = result.RefreshExpiresAt;
        var jwt = new JwtSecurityToken(issuer, audience,
        [
            new("sub", result.UserId.ToString()),
            new("sid", result.SessionId.ToString()),
            new("jti", Guid.NewGuid().ToString()),
            new("iat", now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        ], expires: expires, signingCredentials: new SigningCredentials(active, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(jwt), jwt.ValidTo);
    }

    public void Configure(JwtBearerOptions options)
    {
        options.MapInboundClaims = false;
        options.SaveToken = false;
        options.IncludeErrorDetails = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = keys,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateIssuer = true, ValidIssuer = issuer,
            ValidateAudience = true, ValidAudience = audience,
            RequireExpirationTime = true, ValidateLifetime = true, ClockSkew = TimeSpan.Zero,
            NameClaimType = "sub"
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal!;
                if (!Guid.TryParse(principal.FindFirstValue("sub"), out var userId)
                    || !Guid.TryParse(principal.FindFirstValue("sid"), out var sessionId)
                    || !Guid.TryParse(principal.FindFirstValue("jti"), out _)
                    || !long.TryParse(principal.FindFirstValue("iat"), out _))
                {
                    context.Fail("Invalid claims.");
                    return;
                }
                var services = context.HttpContext.RequestServices;
                var session = await services.GetRequiredService<AuthService>()
                    .AuthenticateAsync(userId, sessionId, context.HttpContext.RequestAborted);
                if (session is null)
                {
                    context.Fail("Inactive session.");
                    return;
                }

                services.GetRequiredService<CurrentUser>().Set(session);
                // Discard any role claim supplied by the token. Authorization uses the live database role.
                context.Principal = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, session.UserId.ToString()),
                     new Claim(ClaimTypes.Role, session.Role)], JwtBearerDefaults.AuthenticationScheme));
            }
        };
    }
}

internal static class AuthenticationRegistration
{
    public static void AddAccountAuthentication(this IServiceCollection services)
    {
        services.AddSingleton<AccessTokens>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<AccessTokens>((options, tokens) => tokens.Configure(options));
        services.AddAuthorization(options =>
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-Token";
            options.Cookie.Name = "__Host-QuranCircles.Csrf";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.Path = "/";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.SuppressReadingTokenFromFormBody = true;
        });
    }
}
