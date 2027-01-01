using QuranCircles.BS.Features.Audit;
using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Education;
using QuranCircles.BS.Features.Notifications;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Education;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Features.Revisions;
using QuranCircles.Data.Features.Revisions.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Revisions;

public sealed class RevisionService(IRevisionRepository records, EducationAccess access, IEducationContextRepository contexts,
    NotificationService notifications, IUnitOfWork work)
{
    public Task<RevisionDetails> CreateAsync(Guid mosqueId, Guid studentId, CreateRevision input,
        IPAddress? ip, CancellationToken ct) => access.TransactionAsync(async () =>
        {
            var actor = await access.LockActorAsync(ct);
            if (!await records.HasReadContextAsync(actor, mosqueId, studentId, ct)) throw new EducationException(EducationError.Missing);
            var candidate = await contexts.CurrentAsync(mosqueId, studentId, ct)
                ?? throw new EducationException(EducationError.Conflict, "يحتاج الطالب تسجيلاً وتعيين معلم حاليين.");
            Owner(actor, candidate);
            await access.LockContextAsync(actor, candidate, ct);
            if (!await records.HasReadContextAsync(actor, mosqueId, studentId, ct)) throw new EducationException(EducationError.Missing);
            var context = await contexts.CurrentAsync(mosqueId, studentId, ct)
                ?? throw new EducationException(EducationError.Conflict);
            if (context.EnrollmentId != candidate.EnrollmentId || context.AssignmentId != candidate.AssignmentId)
                throw new EducationException(EducationError.Conflict);
            EducationAccess.Writer(actor, context, "المراجعة");
            var now = access.Now;
            var record = new RevisionRecord
            {
                Id = Guid.NewGuid(), StudentEnrollmentId = context.EnrollmentId,
                CircleTeacherId = context.AssignmentId, CircleId = context.CircleId,
                RevisionAt = input.RevisionAt.HasValue ? EducationTime.Microseconds(input.RevisionAt.Value.UtcDateTime) : now,
                JuzNumber = input.JuzNumber, FromPage = input.FromPage, ToPage = input.ToPage,
                Rating = Rating(input.Rating), RevisionText = EducationAccess.Text(input.RevisionText), Notes = EducationAccess.Text(input.Notes),
                CreatedAt = now, CreatedByUserId = actor.UserId
            };
            access.Validate(record.JuzNumber, record.FromPage, record.ToPage, record.RevisionAt, context, now, "المراجعة");
            records.Add(record);
            access.Append(actor.UserId, mosqueId, record.Id, "RevisionRecord", AuditAction.RevisionCreated, null,
                new RevisionAudit(StudentId: studentId, EnrollmentId: record.StudentEnrollmentId,
                    AssignmentId: record.CircleTeacherId, CircleId: record.CircleId,
                    RevisionAt: record.RevisionAt, JuzNumber: record.JuzNumber,
                    FromPage: record.FromPage, ToPage: record.ToPage,
                    RevisionText: record.RevisionText, Notes: record.Notes, Rating: record.Rating), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, record.Id, NotificationType.RevisionCreated)], ct);
            await work.SaveChangesAsync(ct);
            return RevisionMapping.Details(await records.GetAsync(actor, mosqueId, studentId, record.Id, false, ct)
                ?? throw new EducationException(EducationError.Missing));
        }, ct);

    public Task<RevisionDetails> PatchAsync(Guid mosqueId, Guid studentId, Guid id, uint version,
        IReadOnlyDictionary<string, object?> changes, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var actor = await access.LockActorAsync(ct);
            var (entry, record) = await LockAsync(actor, mosqueId, studentId, id, ct);
            if (record.DeletedAt != null) throw new EducationException(EducationError.Missing);
            EducationAccess.Writer(actor, entry.Context, "المراجعة");
            Version(record, version);
            var before = new Dictionary<string, object?>();
            var after = new Dictionary<string, object?>();
            void Set<T>(string key, T old, T value, Action<T> assign)
            {
                if (EqualityComparer<T>.Default.Equals(old, value)) return;
                before[key] = old; after[key] = value; assign(value);
            }
            foreach (var (key, value) in changes)
            {
                switch (key)
                {
                    case "juzNumber": Set(key, record.JuzNumber, RequiredShort(value), v => record.JuzNumber = v); break;
                    case "fromPage": Set(key, record.FromPage, RequiredShort(value), v => record.FromPage = v); break;
                    case "toPage": Set(key, record.ToPage, RequiredShort(value), v => record.ToPage = v); break;
                    case "revisionAt":
                        if (value is not DateTimeOffset instant) throw new EducationException(EducationError.InvalidInput);
                        Set(key, record.RevisionAt, EducationTime.Microseconds(instant.UtcDateTime), v => record.RevisionAt = v); break;
                    case "rating": Set(key, record.Rating, Rating(value), v => record.Rating = v); break;
                    case "revisionText": Set(key, record.RevisionText, Text(value), v => record.RevisionText = v); break;
                    case "notes": Set(key, record.Notes, Text(value), v => record.Notes = v); break;
                    default: throw new EducationException(EducationError.InvalidInput);
                }
            }
            var now = access.Now;
            access.Validate(record.JuzNumber, record.FromPage, record.ToPage, record.RevisionAt, entry.Context, now, "المراجعة");
            if (after.Count == 0) return RevisionMapping.Details(entry);
            record.UpdatedAt = now; record.UpdatedByUserId = actor.UserId;
            access.Append(actor.UserId, mosqueId, record.Id, "RevisionRecord", AuditAction.RevisionUpdated,
                AuditContract.Changes<RevisionAudit>(before),
                AuditContract.Changes<RevisionAudit>(after), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, id, NotificationType.RevisionUpdated)], ct);
            await work.SaveChangesAsync(ct);
            return RevisionMapping.Details(await records.GetAsync(actor, mosqueId, studentId, id, false, ct)
                ?? throw new EducationException(EducationError.Missing));
        }, ct);

    public Task DeleteAsync(Guid mosqueId, Guid studentId, Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var actor = await access.LockActorAsync(ct);
            var (entry, record) = await LockAsync(actor, mosqueId, studentId, id, ct);
            Owner(actor, entry.Context);
            if (record.DeletedAt != null) return false;
            EducationAccess.Writer(actor, entry.Context, "المراجعة");
            Version(record, version);
            record.DeletedAt = access.Now; record.DeletedByUserId = actor.UserId;
            access.Append(actor.UserId, mosqueId, record.Id, "RevisionRecord", AuditAction.RevisionDeleted,
                new DeletionAudit(),
                new DeletionAudit(DeletedAt: record.DeletedAt), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, id, NotificationType.RevisionDeleted)], ct);
            return true;
        }, ct);

    private async Task<(RevisionEntry Entry, RevisionRecord Record)> LockAsync(EducationReader actor,
        Guid mosqueId, Guid studentId, Guid id, CancellationToken ct)
    {
        var candidate = await records.GetAsync(actor, mosqueId, studentId, id, true, ct)
            ?? throw new EducationException(EducationError.Missing);
        await access.LockContextAsync(actor, candidate.Context, ct);
        var record = await records.LockAsync(id, ct) ?? throw new EducationException(EducationError.Missing);
        var entry = await records.GetAsync(actor, mosqueId, studentId, id, true, ct)
            ?? throw new EducationException(EducationError.Missing);
        if (record.StudentEnrollmentId != candidate.Record.StudentEnrollmentId || record.CircleTeacherId != candidate.Record.CircleTeacherId)
            throw new EducationException(EducationError.Conflict);
        return (entry, record);
    }

    private static void Owner(EducationReader actor, EducationContextData context)
    {
        if (actor.Role == "Teacher" && actor.UserId != context.TeacherUserId) throw new AccountException(AccountError.Forbidden);
    }

    private static void Version(RevisionRecord record, uint version)
    {
        if (version == 0) throw new EducationException(EducationError.InvalidInput);
        if (record.Version != version) throw new EducationException(EducationError.Conflict);
    }

    private static short RequiredShort(object? value) => value is short number ? number : throw new EducationException(EducationError.InvalidInput);
    private static short? Rating(object? value) => value switch
    {
        null => null, short rating and >= 1 and <= 4 => rating,
        _ => throw new EducationException(EducationError.InvalidInput, "اختر تقييماً صالحاً للمراجعة.")
    };

    private static string? Text(object? value) => value switch
    {
        null => null, string text => EducationAccess.Text(text),
        _ => throw new EducationException(EducationError.InvalidInput)
    };
}
