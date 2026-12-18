using Microsoft.Extensions.DependencyInjection;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Sessions;

namespace QuranCircles.BS;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessServices(this IServiceCollection services) =>
        services.AddSingleton(TimeProvider.System)
            .AddScoped<AccountService>()
            .AddScoped<AuthService>()
            .AddScoped<SessionService>();
}
