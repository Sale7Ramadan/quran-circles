using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace QuranCircles.Api.Authentication;

internal static class AccountLimits
{
    public const string Login = "login", Refresh = "refresh", Csrf = "csrf", Change = "change", Reset = "reset",
        TeacherLink = "teacher-link", GuardianLink = "guardian-link";

    public static void AddAccountLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                User(context) is string user ? Limit(user, 120) : RateLimitPartition.GetNoLimiter("anonymous"));
            options.AddPolicy(Login, context => Limit(Ip(context), 10));
            options.AddPolicy(Refresh, context => Limit(Ip(context), 20));
            options.AddPolicy(Csrf, context => Limit(Ip(context), 30));
            options.AddPolicy(Change, context => Limit(User(context) ?? Ip(context), 5, 15));
            options.AddPolicy(Reset, context => Limit(User(context) ?? Ip(context), 10));
            options.AddPolicy(TeacherLink, context => Limit(User(context) ?? Ip(context), 10));
            options.AddPolicy(GuardianLink, context => Limit(User(context) ?? Ip(context), 10));
            options.OnRejected = (rejected, _) =>
            {
                var response = rejected.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;
                var seconds = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait)
                    ? Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)) : 60;
                response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
                return ValueTask.CompletedTask;
            };
        });

    private static string Ip(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    private static string? User(HttpContext context) => context.User.FindFirstValue(ClaimTypes.NameIdentifier);
    private static RateLimitPartition<string> Limit(string key, int count, int minutes = 1) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = count, Window = TimeSpan.FromMinutes(minutes), QueueLimit = 0
        });
}
