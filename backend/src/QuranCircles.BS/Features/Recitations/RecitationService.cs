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
using QuranCircles.Data.Features.Recitations;
using QuranCircles.Data.Features.Recitations.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Recitations;

public sealed class RecitationService(IRecitationRepository records, EducationAccess access, IEducationContextRepository contexts,
    NotificationService notifications, IUnitOfWork work)
{
    public Task<RecitationDetails> CreateAsync(Guid mosqueId, Guid studentId, CreateRecitation input,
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
            EducationAccess.Writer(actor, context, "التسميع");
            var now = access.Now;
            var record = new RecitationRecord
            {
                Id = Guid.NewGuid(), StudentEnrollmentId = context.EnrollmentId,
                CircleTeacherId = context.AssignmentId, CircleId = context.CircleId,
                RecitationAt = input.RecitationAt.HasValue ? EducationTime.Microseconds(input.RecitationAt.Value.UtcDateTime) : now,
                JuzNumber = input.JuzNumber, FromPage = input.FromPage, ToPage = input.ToPage,
                MemorizationText = EducationAccess.Text(input.MemorizationText),
                RecitationText = EducationAccess.Text(input.RecitationText), Notes = EducationAccess.Text(input.Notes),
                CreatedAt = now, CreatedByUserId = actor.UserId
            };
            access.Validate(record.JuzNumber, record.FromPage, record.ToPage, record.RecitationAt, context, now, "التسميع");
            records.Add(record);
            access.Append(actor.UserId, mosqueId, record.Id, "RecitationRecord", AuditAction.RecitationCreated, null,
                new RecitationAudit(StudentId: studentId, EnrollmentId: record.StudentEnrollmentId,
                    AssignmentId: record.CircleTeacherId, CircleId: record.CircleId,
                    RecitationAt: record.RecitationAt, JuzNumber: record.JuzNumber,
                    FromPage: record.FromPage, ToPage: record.ToPage,
                    MemorizationText: record.MemorizationText,
                    RecitationText: record.RecitationText, Notes: record.Notes), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, record.Id, NotificationType.RecitationCreated)], ct);
            await work.SaveChangesAsync(ct);
            return RecitationMapping.Details(await records.GetAsync(actor, mosqueId, studentId, record.Id, false, ct)
                ?? throw new EducationException(EducationError.Missing));
        }, ct);

    public Task<RecitationDetails> PatchAsync(Guid mosqueId, Guid studentId, Guid id, uint version,
        IReadOnlyDictionary<string, object?> changes, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var actor = await access.LockActorAsync(ct);
            var (entry, record) = await LockAsync(actor, mosqueId, studentId, id, ct);
            if (record.DeletedAt != null) throw new EducationException(EducationError.Missing);
            EducationAccess.Writer(actor, entry.Context, "التسميع");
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
                    case "recitationAt":
                        if (value is not DateTimeOffset instant) throw new EducationException(EducationError.InvalidInput);
                        Set(key, record.RecitationAt, EducationTime.Microseconds(instant.UtcDateTime), v => record.RecitationAt = v); break;
                    case "memorizationText": Set(key, record.MemorizationText, Text(value), v => record.MemorizationText = v); break;
                    case "recitationText": Set(key, record.RecitationText, Text(value), v => record.RecitationText = v); break;
                    case "notes": Set(key, record.Notes, Text(value), v => record.Notes = v); break;
                    default: throw new EducationException(EducationError.InvalidInput);
                }
            }
            var now = access.Now;
            access.Validate(record.JuzNumber, record.FromPage, record.ToPage, record.RecitationAt, entry.Context, now, "التسميع");
            if (after.Count == 0) return RecitationMapping.Details(entry);
            record.UpdatedAt = now; record.UpdatedByUserId = actor.UserId;
            access.Append(actor.UserId, mosqueId, record.Id, "RecitationRecord", AuditAction.RecitationUpdated,
                AuditContract.Changes<RecitationAudit>(before),
                AuditContract.Changes<RecitationAudit>(after), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, id, NotificationType.RecitationUpdated)], ct);
            await work.SaveChangesAsync(ct);
            return RecitationMapping.Details(await records.GetAsync(actor, mosqueId, studentId, id, false, ct)
                ?? throw new EducationException(EducationError.Missing));
        }, ct);

    public Task DeleteAsync(Guid mosqueId, Guid studentId, Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var actor = await access.LockActorAsync(ct);
            var (entry, record) = await LockAsync(actor, mosqueId, studentId, id, ct);
            Owner(actor, entry.Context);
            if (record.DeletedAt != null) return false;
            EducationAccess.Writer(actor, entry.Context, "التسميع");
            Version(record, version);
            record.DeletedAt = access.Now; record.DeletedByUserId = actor.UserId;
            access.Append(actor.UserId, mosqueId, record.Id, "RecitationRecord", AuditAction.RecitationDeleted,
                new DeletionAudit(),
                new DeletionAudit(DeletedAt: record.DeletedAt), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, id, NotificationType.RecitationDeleted)], ct);
            return true;
        }, ct);

    private async Task<(RecitationEntry Entry, RecitationRecord Record)> LockAsync(EducationReader actor,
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

    private static void Version(RecitationRecord record, uint version)
    {
        if (version == 0) throw new EducationException(EducationError.InvalidInput);
        if (record.Version != version) throw new EducationException(EducationError.Conflict);
    }

    private static short RequiredShort(object? value) => value is short number ? number : throw new EducationException(EducationError.InvalidInput);
    private static string? Text(object? value) => value switch
    {
        null => null, string text => EducationAccess.Text(text),
        _ => throw new EducationException(EducationError.InvalidInput)
    };
}
