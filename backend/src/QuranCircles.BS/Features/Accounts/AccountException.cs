namespace QuranCircles.BS.Features.Accounts;

public sealed class AccountException(AccountError error, string? message = null) : Exception(message)
{
    public AccountError Error { get; } = error;
    public string? SafeTitle { get; } = message;
}
