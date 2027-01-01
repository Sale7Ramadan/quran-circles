using System.Text;
using Microsoft.AspNetCore.Identity;

namespace QuranCircles.Data.Identity;

internal sealed class PasswordValidator : IPasswordValidator<ApplicationUser>
{
    internal const int MinimumLength = 8;

    public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager,
        ApplicationUser user, string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.EnumerateRunes().Count() is < MinimumLength or > 128)
            return Task.FromResult(Error("PasswordLength"));
        if (!password.EnumerateRunes().Any(Rune.IsLetter) || !password.EnumerateRunes().Any(Rune.IsDigit))
            return Task.FromResult(Error("PasswordLetterAndDigit"));
        return Task.FromResult(IdentityResult.Success);
    }

    private static IdentityResult Error(string code) => IdentityResult.Failed(new IdentityError { Code = code });
}
