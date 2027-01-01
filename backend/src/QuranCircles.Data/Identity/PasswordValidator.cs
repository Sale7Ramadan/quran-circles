using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;

namespace QuranCircles.Data.Identity;

internal sealed class PasswordValidator(IPwnedPasswordChecker checker, IHostEnvironment environment)
    : IPasswordValidator<ApplicationUser>
{
    internal const int MinimumLength = 8;

    private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
    {
        "123456789012345", "1234567890123456", "passwordpassword", "qwertyuiopasdfgh",
        "qwertyuiop12345", "password123456789", "qurancircles123", "adminadminadmin"
    };

    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager,
        ApplicationUser user, string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.EnumerateRunes().Count() is < MinimumLength or > 128)
            return Error("PasswordLength");
        if (!password.EnumerateRunes().Any(Rune.IsLetter) || !password.EnumerateRunes().Any(Rune.IsDigit))
            return Error("PasswordLetterAndDigit");
        if (environment.IsDevelopment()) return IdentityResult.Success;
        if (Common.Contains(password))
            return Error("CompromisedPassword");

        return await checker.IsPwnedAsync(password) switch
        {
            true => Error("CompromisedPassword"),
            false => IdentityResult.Success,
            null => Error("PasswordCheckUnavailable")
        };
    }

    private static IdentityResult Error(string code) => IdentityResult.Failed(new IdentityError { Code = code });
}
