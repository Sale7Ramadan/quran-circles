using QuranCircles.BS.Features.Accounts;

namespace QuranCircles.Api.Authentication;

internal sealed class CurrentUser : ICurrentUser
{
    private CurrentSession? session;

    public CurrentSession Session => session ?? throw new AccountException(AccountError.Unauthorized);

    public void Set(CurrentSession value) => session = value;
}
