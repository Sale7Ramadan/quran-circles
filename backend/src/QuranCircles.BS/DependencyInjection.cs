using Microsoft.Extensions.DependencyInjection;
using QuranCircles.BS.Features.Accounts;

namespace QuranCircles.BS;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessServices(this IServiceCollection services) =>
        services.AddSingleton(TimeProvider.System)
            .AddScoped<AccountService>()
            .AddScoped<AuthService>();
}
