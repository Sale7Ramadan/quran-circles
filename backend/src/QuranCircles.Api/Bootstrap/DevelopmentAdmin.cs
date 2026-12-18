using QuranCircles.BS.Features.Accounts;

namespace QuranCircles.Api.Bootstrap;

internal static class DevelopmentAdmin
{
    public const string Command = "bootstrap-superadmin";
    private const string UserName = "admin";

    public static async Task<int> RunAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            Console.Error.WriteLine("Local admin setup is available in Development only.");
            return 1;
        }

        var password = app.Configuration["DevelopmentAdmin:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            Console.Error.WriteLine("Run backend/setup-development.ps1 first.");
            return 1;
        }

        await using var scope = app.Services.CreateAsyncScope();
        try
        {
            var accounts = scope.ServiceProvider.GetRequiredService<AccountService>();
            var created = await accounts.BootstrapAsync(UserName, password, CancellationToken.None);
            Console.WriteLine(created ? "Development admin created." : "Accounts already exist. No changes.");
            return 0;
        }
        catch (AccountException ex)
        {
            Console.Error.WriteLine($"Setup failed: {ex.Error}");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Setup failed: {ex.GetType().Name}");
            return 1;
        }
    }
}
