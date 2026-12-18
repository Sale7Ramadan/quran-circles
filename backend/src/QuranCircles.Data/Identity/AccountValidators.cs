using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;

namespace QuranCircles.Data.Identity;

internal sealed partial class UserNameValidator : IUserValidator<ApplicationUser>
{
    [GeneratedRegex(@"\A[a-zA-Z0-9._-]{3,50}\z")]
    private static partial Regex Allowed();

    public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user) =>
        Task.FromResult(Allowed().IsMatch(user.UserName ?? "")
            ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError { Code = "InvalidUserName" }));
}

internal sealed class PasswordValidator(IPwnedPasswordChecker checker) : IPasswordValidator<ApplicationUser>
{
    private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
    {
        "123456789012345", "1234567890123456", "passwordpassword", "qwertyuiopasdfgh",
        "qwertyuiop12345", "password123456789", "qurancircles123", "adminadminadmin"
    };

    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager,
        ApplicationUser user, string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.EnumerateRunes().Count() is < 15 or > 128)
            return Error("PasswordLength");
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
