using Microsoft.AspNetCore.Identity;

namespace QuranCircles.BS.Features.Accounts;

internal static class IdentityResultGuard
{
    public static void Ensure(IdentityResult result, string passwordField = "password")
    {
        if (result.Succeeded) return;
        throw result.Errors.First().Code switch
        {
            "PasswordCheckUnavailable" => new AccountException(AccountError.PasswordCheckUnavailable,
                "تعذّر فحص كلمة المرور حالياً. أعد المحاولة لاحقاً."),
            "CompromisedPassword" => new AccountException(AccountError.PasswordRejected,
                "كلمة المرور شائعة أو ظهرت في تسريب سابق. اختر كلمة أخرى.", passwordField),
            "PasswordMismatch" => new AccountException(AccountError.PasswordRejected,
                "كلمة المرور الحالية غير صحيحة.", "currentPassword"),
            "PasswordTooShort" or "PasswordLength" => new AccountException(AccountError.PasswordRejected,
                "أدخل كلمة مرور من 8 إلى 128 محرفاً.", passwordField),
            "PasswordLetterAndDigit" => new AccountException(AccountError.PasswordRejected,
                "أضف حرفاً واحداً ورقماً واحداً على الأقل إلى كلمة المرور.", passwordField),
            "InvalidUserName" => new AccountException(AccountError.InvalidInput,
                "أدخل اسم مستخدم من 3 إلى 50 محرفاً. يُسمح بحروف إنجليزية وأرقام ونقطة وشرطة وشرطة سفلية.", "userName"),
            "DuplicateUserName" => new AccountException(AccountError.Conflict,
                "اسم المستخدم مستخدم. اختر اسماً آخر.", "userName"),
            _ => new AccountException(AccountError.Conflict)
        };
    }
}
