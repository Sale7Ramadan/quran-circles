using System.Net;
using Microsoft.Extensions.Logging;
using QuranCircles.BS.Features.Files;
using QuranCircles.Data.FileStorage;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Library;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Library;

public sealed partial class LibraryService(ILibraryRepository library, IAccountRepository accounts,
    ISessionRepository sessions, IAuditRepository audit, IUnitOfWork work, ICurrentUser current, TimeProvider clock,
    ImageService images, IFileStorage storage, FileUploadOptions limits, ILogger<LibraryService> logger)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private Guid Admin()
    {
        var actor = current.Session;
        if (actor.Role != Roles.SuperAdmin) throw new AccountException(AccountError.Forbidden);
        return actor.UserId;
    }

    private async Task<T> WriteAsync<T>(Func<Guid, Task<T>> operation, CancellationToken ct)
    {
        var userId = Admin();
        try
        {
            return await work.ExecuteAsync(async () =>
            {
                await accounts.LockUserAsync(userId, ct);
                var live = await sessions.LiveAsync(userId, current.Session.SessionId, Now, ct)
                    ?? throw new AccountException(AccountError.Unauthorized);
                if (live.Role != Roles.SuperAdmin) throw new AccountException(AccountError.Forbidden);
                return await operation(userId);
            }, ct);
        }
        catch (ConcurrencyConflictException) { throw Conflict(); }
        catch (ConstraintConflictException)
        {
            throw new LibraryException(LibraryError.Conflict, "تحقّق من التصنيف والمواد المرتبطة به ثم أعد المحاولة.");
        }
    }

    private void Log(Guid userId, AuditAction action, string type, Guid id, IPAddress? ip, object? before, object? after)
    {
        audit.Append(new AuditLog
        {
            UserId = userId, EntityType = type, EntityId = id.ToString(), Action = action,
            OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = after == null ? null : JsonSerializer.Serialize(after),
            CreatedAt = Now, IpAddress = ip
        });
    }

    private static LibraryException Missing() => new(LibraryError.NotFound, "المحتوى المطلوب غير متاح حالياً.");
    private static LibraryException Conflict() => new(LibraryError.Conflict, "تغيّرت البيانات. حدّث الصفحة قبل إعادة المحاولة.");
    private static LibraryException Invalid() => new(LibraryError.Invalid, "تحقّق من البيانات المطلوبة وترتيب العرض.");

    private static void CheckVersion(uint expected, uint actual)
    {
        if (expected == 0) throw Invalid();
        if (expected != actual) throw Conflict();
    }

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string Required(string? value, int max) =>
        Text(value) is { } text && text.Length <= max ? text : throw Invalid();
    private static int Order(int order) => order >= 0 ? order : throw Invalid();
}
