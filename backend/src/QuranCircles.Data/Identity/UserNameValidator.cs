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
