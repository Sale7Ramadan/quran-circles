using Microsoft.AspNetCore.Identity;

namespace QuranCircles.BS.Features.Accounts;

internal static class IdentityResultGuard
{
    public static void Ensure(IdentityResult result)
    {
        if (result.Succeeded) return;
        throw result.Errors.First().Code switch
        {
            "PasswordCheckUnavailable" => new AccountException(AccountError.PasswordCheckUnavailable,
                "تعذّر فحص كلمة المرور حالياً. أعد المحاولة لاحقاً."),
            "CompromisedPassword" => new AccountException(AccountError.PasswordRejected,
                "كلمة المرور شائعة أو ظهرت في تسريب سابق. اختر كلمة أخرى."),
            "PasswordMismatch" => new AccountException(AccountError.PasswordRejected, "كلمة المرور الحالية غير صحيحة."),
            "PasswordTooShort" or "PasswordLength" => new AccountException(AccountError.PasswordRejected,
                "يجب أن يتراوح طول كلمة المرور بين 15 و128 حرفاً."),
            "InvalidUserName" => new AccountException(AccountError.InvalidInput,
                "اسم المستخدم من 3 إلى 50 محرفاً إنجليزياً أو رقماً أو نقطة أو شرطة."),
            _ => new AccountException(AccountError.Conflict)
        };
    }
}
