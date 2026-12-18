namespace QuranCircles.BS.Features.Accounts;

internal static class AccountPhone
{
    public static string? Normalize(string? value)
    {
        var phone = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (phone?.Length > 20)
            throw new AccountException(AccountError.InvalidInput, "رقم الهاتف لا يتجاوز 20 محرفاً.");
        return phone;
    }
}
