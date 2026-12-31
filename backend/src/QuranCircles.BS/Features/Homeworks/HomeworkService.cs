using QuranCircles.BS.Features.Audit;
using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Education;
using QuranCircles.BS.Features.Notifications;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Education;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Homeworks;
using QuranCircles.Data.Features.Homeworks.Models;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Homeworks;

public sealed class HomeworkService(IHomeworkRepository records, EducationAccess access, IEducationContextRepository contexts,
    NotificationService notifications, IUnitOfWork work)
{
    public Task<HomeworkDetails> CreateAsync(Guid mosqueId, Guid studentId, CreateHomework input,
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
            EducationAccess.Writer(actor, context, "الواجب");
            var now = access.Now;
            var record = new HomeworkRecord
            {
                Id = Guid.NewGuid(), StudentEnrollmentId = context.EnrollmentId,
                CircleTeacherId = context.AssignmentId, CircleId = context.CircleId,
                JuzNumber = input.JuzNumber, FromPage = input.FromPage, ToPage = input.ToPage,
                Description = EducationAccess.Text(input.Description), DueDate = input.DueDate,
                CreatedAt = now, CreatedByUserId = actor.UserId
            };
            access.Validate(record.JuzNumber, record.FromPage, record.ToPage, record.CreatedAt, context, now, "الواجب");
            records.Add(record);
            access.Append(actor.UserId, mosqueId, record.Id, "HomeworkRecord", AuditAction.HomeworkCreated, null,
                new HomeworkAudit(StudentId: studentId, EnrollmentId: record.StudentEnrollmentId,
                    AssignmentId: record.CircleTeacherId, CircleId: record.CircleId,
                    CreatedAt: record.CreatedAt, JuzNumber: record.JuzNumber,
                    FromPage: record.FromPage, ToPage: record.ToPage,
                    Description: record.Description, DueDate: record.DueDate), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, record.Id, NotificationType.HomeworkCreated)], ct);
            await work.SaveChangesAsync(ct);
            return HomeworkMapping.Details(await records.GetAsync(actor, mosqueId, studentId, record.Id, false, ct)
                ?? throw new EducationException(EducationError.Missing));
        }, ct);

    public Task<HomeworkDetails> PatchAsync(Guid mosqueId, Guid studentId, Guid id, uint version,
        IReadOnlyDictionary<string, object?> changes, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var actor = await access.LockActorAsync(ct);
            var (entry, record) = await LockAsync(actor, mosqueId, studentId, id, ct);
            if (record.DeletedAt != null) throw new EducationException(EducationError.Missing);
            EducationAccess.Writer(actor, entry.Context, "الواجب");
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
                    case "description": Set(key, record.Description, Text(value), v => record.Description = v); break;
                    case "dueDate":
                        if (value is not null and not DateOnly) throw new EducationException(EducationError.InvalidInput);
                        Set(key, record.DueDate, (DateOnly?)value, v => record.DueDate = v); break;
                    default: throw new EducationException(EducationError.InvalidInput);
                }
            }
            var now = access.Now;
            access.Validate(record.JuzNumber, record.FromPage, record.ToPage, record.CreatedAt, entry.Context, now, "الواجب");
            if (after.Count == 0) return HomeworkMapping.Details(entry);
            record.UpdatedAt = now; record.UpdatedByUserId = actor.UserId;
            access.Append(actor.UserId, mosqueId, record.Id, "HomeworkRecord", AuditAction.HomeworkUpdated,
                AuditContract.Changes<HomeworkAudit>(before),
                AuditContract.Changes<HomeworkAudit>(after), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, id, NotificationType.HomeworkUpdated)], ct);
            await work.SaveChangesAsync(ct);
            return HomeworkMapping.Details(await records.GetAsync(actor, mosqueId, studentId, id, false, ct)
                ?? throw new EducationException(EducationError.Missing));
        }, ct);

    public Task DeleteAsync(Guid mosqueId, Guid studentId, Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var actor = await access.LockActorAsync(ct);
            var (entry, record) = await LockAsync(actor, mosqueId, studentId, id, ct);
            Owner(actor, entry.Context);
            if (record.DeletedAt != null) return false;
            EducationAccess.Writer(actor, entry.Context, "الواجب");
            Version(record, version);
            record.DeletedAt = access.Now; record.DeletedByUserId = actor.UserId;
            access.Append(actor.UserId, mosqueId, record.Id, "HomeworkRecord", AuditAction.HomeworkDeleted,
                new DeletionAudit(),
                new DeletionAudit(DeletedAt: record.DeletedAt), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, id, NotificationType.HomeworkDeleted)], ct);
            return true;
        }, ct);

    private async Task<(HomeworkEntry Entry, HomeworkRecord Record)> LockAsync(EducationReader actor,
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

    private static void Version(HomeworkRecord record, uint version)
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
