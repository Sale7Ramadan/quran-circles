using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddDataServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("QuranCircles");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:QuranCircles is required.");
        }

        NpgsqlConnectionStringBuilder settings;
        try
        {
            settings = new NpgsqlConnectionStringBuilder(connectionString);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
        {
            throw new InvalidOperationException("ConnectionStrings:QuranCircles has an invalid format.");
        }

        if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.Database))
        {
            throw new InvalidOperationException("ConnectionStrings:QuranCircles requires Host and Database.");
        }

        services.AddDbContext<QuranCirclesDbContext>(options => options.UseNpgsql(connectionString));

        // Keep the seven Identity tables with text login keys and no passkey table.
        services.AddIdentityCore<ApplicationUser>(options =>
                options.Stores.SchemaVersion = IdentitySchemaVersions.Version1)
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<QuranCirclesDbContext>();

        return services;
    }
}
