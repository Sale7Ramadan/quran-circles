using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Education;
using QuranCircles.BS.Features.Notifications;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Education;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Examinations;
using QuranCircles.Data.Features.Examinations.Models;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Examinations;

public sealed class ExaminationService(IExaminationRepository records, EducationAccess access, IEducationContextRepository contexts,
    NotificationService notifications, IUnitOfWork work)
{
    public const int MaxQuestions = 100;
    public const int MaxTitleLength = 200;

    public Task<ExaminationDetails> CreateAsync(Guid mosqueId, Guid studentId, CreateExamination input,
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
            EducationAccess.Writer(actor, context, "الاختبار");
            var now = access.Now;
            var questions = Normalize(input.Questions);
            var record = new Examination
            {
                Id = Guid.NewGuid(), StudentEnrollmentId = context.EnrollmentId,
                CircleTeacherId = context.AssignmentId, CircleId = context.CircleId,
                Title = Title(input.Title),
                ExaminationAt = input.ExaminationAt.HasValue ? EducationTime.Microseconds(input.ExaminationAt.Value.UtcDateTime) : now,
                Result = Result(input.Result), Notes = EducationAccess.Text(input.Notes),
                CreatedAt = now, CreatedByUserId = actor.UserId
            };
            ValidateTime(record.ExaminationAt, context, now);
            records.Add(record);
            foreach (var question in questions) records.Add(Question(record.Id, question));
            access.Append(actor.UserId, mosqueId, record.Id, "Examination", AuditAction.ExaminationCreated, null,
                Snapshot(studentId, record, questions), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, record.Id, NotificationType.ExaminationCreated)], ct);
            await work.SaveChangesAsync(ct);
            return ExaminationMapping.Details(await records.GetAsync(actor, mosqueId, studentId, record.Id, false, ct)
                ?? throw new EducationException(EducationError.Missing));
        }, ct);

    public Task<ExaminationDetails> ReplaceAsync(Guid mosqueId, Guid studentId, Guid id, uint version,
        ReplaceExamination input, IPAddress? ip, CancellationToken ct) => access.TransactionAsync(async () =>
        {
            var actor = await access.LockActorAsync(ct);
            var (entry, record) = await LockAsync(actor, mosqueId, studentId, id, ct);
            if (record.DeletedAt != null) throw new EducationException(EducationError.Missing);
            EducationAccess.Writer(actor, entry.Context, "الاختبار");
            Version(record, version);
            var now = access.Now;
            var title = Title(input.Title);
            var occurred = EducationTime.Microseconds(input.ExaminationAt.UtcDateTime);
            var result = Result(input.Result);
            var notes = EducationAccess.Text(input.Notes);
            var questions = Normalize(input.Questions);
            ValidateTime(occurred, entry.Context, now);
            var current = await records.QuestionsAsync(id, ct);
            if (Same(record, current, title, occurred, result, notes, questions))
                return ExaminationMapping.Details(entry);
            var before = Snapshot(studentId, record, current.Select(FromEntity).ToArray());
            record.Title = title; record.ExaminationAt = occurred; record.Result = result; record.Notes = notes;
            record.UpdatedAt = now; record.UpdatedByUserId = actor.UserId;
            records.Remove(current);
            // Persist deletes before inserts so replaced question numbers cannot collide with the unique index.
            await work.SaveChangesAsync(ct);
            foreach (var question in questions) records.Add(Question(record.Id, question));
            access.Append(actor.UserId, mosqueId, record.Id, "Examination", AuditAction.ExaminationUpdated, before,
                Snapshot(studentId, record, questions), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, id, NotificationType.ExaminationUpdated)], ct);
            await work.SaveChangesAsync(ct);
            return ExaminationMapping.Details(await records.GetAsync(actor, mosqueId, studentId, id, false, ct)
                ?? throw new EducationException(EducationError.Missing));
        }, ct);

    public Task DeleteAsync(Guid mosqueId, Guid studentId, Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var actor = await access.LockActorAsync(ct);
            var (entry, record) = await LockAsync(actor, mosqueId, studentId, id, ct);
            Owner(actor, entry.Context);
            if (record.DeletedAt != null) return false;
            EducationAccess.Writer(actor, entry.Context, "الاختبار");
            Version(record, version);
            record.DeletedAt = access.Now; record.DeletedByUserId = actor.UserId;
            access.Append(actor.UserId, mosqueId, record.Id, "Examination", AuditAction.ExaminationDeleted,
                new DeletionAudit(),
                new DeletionAudit(DeletedAt: record.DeletedAt), ip, studentId);
            await notifications.StageAsync(mosqueId, [new(studentId, id, NotificationType.ExaminationDeleted)], ct);
            return true;
        }, ct);

    private async Task<(ExaminationEntry Entry, Examination Record)> LockAsync(EducationReader actor,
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

    private static void Version(Examination record, uint version)
    {
        if (version == 0) throw new EducationException(EducationError.InvalidInput);
        if (record.Version != version) throw new EducationException(EducationError.Conflict);
    }

    private static void ValidateTime(DateTime occurredAt, EducationContextData c, DateTime now)
    {
        if (occurredAt > now || occurredAt < c.EnrolledAt || occurredAt < c.AssignedAt ||
            occurredAt < c.StudentJoinedAt || occurredAt < c.TeacherJoinedAt)
            throw new EducationException(EducationError.InvalidInput, "وقت الاختبار خارج الحدود المسموحة.");
    }

    private static string Title(string? value)
    {
        var title = value?.Trim() ?? "";
        if (title.Length is 0 or > MaxTitleLength) throw new EducationException(EducationError.InvalidInput);
        return title;
    }

    private static ExaminationResult Result(short value) =>
        value is 1 or 2 ? (ExaminationResult)value : throw new EducationException(EducationError.InvalidInput);

    private static ExaminationQuestionInput[] Normalize(IReadOnlyList<ExaminationQuestionInput>? questions)
    {
        if (questions == null || questions.Count is < 1 or > MaxQuestions)
            throw new EducationException(EducationError.InvalidInput, "يلزم سؤال واحد على الأقل وحتى 100 سؤال.");
        var numbers = new HashSet<short>();
        var normalized = new ExaminationQuestionInput[questions.Count];
        for (var i = 0; i < questions.Count; i++)
        {
            var question = questions[i] ?? throw new EducationException(EducationError.InvalidInput);
            if (question.QuestionNumber < 1 || !numbers.Add(question.QuestionNumber))
                throw new EducationException(EducationError.InvalidInput, "رقم السؤال يجب أن يكون فريداً وأكبر من أو يساوي 1.");
            var max = Score(question.MaxScore); var obtained = Score(question.ObtainedScore);
            if (max.HasValue != obtained.HasValue || (max.HasValue && (max <= 0 || obtained < 0 || obtained > max)))
                throw new EducationException(EducationError.InvalidInput, "العلامتان معاً أو كلتاهما فارغتان، والعظمى أكبر من صفر والمحصلة ضمنها.");
            normalized[i] = new(question.QuestionNumber, EducationAccess.Text(question.QuestionText), max, obtained,
                EducationAccess.Text(question.Notes));
        }
        return [.. normalized.OrderBy(q => q.QuestionNumber)];
    }

    private static decimal? Score(decimal? value)
    {
        if (!value.HasValue) return null;
        if (decimal.Round(value.Value, 2) != value.Value || value.Value is < 0 or > 999999.99m)
            throw new EducationException(EducationError.InvalidInput);
        return value;
    }

    private static ExaminationQuestion Question(Guid examinationId, ExaminationQuestionInput input) => new()
    {
        Id = Guid.NewGuid(), ExaminationId = examinationId, QuestionNumber = input.QuestionNumber,
        QuestionText = input.QuestionText, MaxScore = input.MaxScore, ObtainedScore = input.ObtainedScore, Notes = input.Notes
    };

    private static ExaminationQuestionInput FromEntity(ExaminationQuestion question) =>
        new(question.QuestionNumber, question.QuestionText, question.MaxScore, question.ObtainedScore, question.Notes);

    private static bool Same(Examination record, IReadOnlyList<ExaminationQuestion> current, string title,
        DateTime occurred, ExaminationResult result, string? notes, ExaminationQuestionInput[] questions)
    {
        if (record.Title != title || record.ExaminationAt != occurred || record.Result != result || record.Notes != notes ||
            current.Count != questions.Length) return false;
        var ordered = current.OrderBy(q => q.QuestionNumber).ToArray();
        for (var i = 0; i < questions.Length; i++)
        {
            var left = ordered[i]; var right = questions[i];
            if (left.QuestionNumber != right.QuestionNumber || left.QuestionText != right.QuestionText ||
                left.MaxScore != right.MaxScore || left.ObtainedScore != right.ObtainedScore || left.Notes != right.Notes)
                return false;
        }
        return true;
    }

    private static ExamAudit Snapshot(Guid studentId, Examination record, IReadOnlyList<ExaminationQuestionInput> questions) =>
        new(studentId, record.StudentEnrollmentId, record.CircleTeacherId, record.CircleId,
            record.Title, record.ExaminationAt, (short)record.Result, record.Notes,
            questions.Select(q => new AuditQuestion(q.QuestionNumber, q.QuestionText, q.MaxScore, q.ObtainedScore, q.Notes)).ToArray());
}
