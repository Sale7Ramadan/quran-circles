using QuranCircles.BS.Features.Audit;
using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Teachers;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Teachers.Models;

namespace QuranCircles.BS.Features.Circles;

public sealed class CircleService(ICircleRepository circles, ITeacherRepository teachers,
    CircleAccess access, IUnitOfWork work)
{
    public async Task<CircleListResponse> ListAsync(Guid mosqueId, int page, int pageSize, string? search,
        bool? isActive, short? gender, Guid? levelId, Guid? teacherId, string sortBy, bool descending, CancellationToken ct)
    {
        CircleAccess.Page(page, pageSize);
        if (search?.Length > 150 || sortBy is not ("name" or "createdAt") ||
            (gender != null && gender is not (1 or 2)) || levelId == Guid.Empty || teacherId == Guid.Empty)
            throw new CircleException(CircleError.InvalidInput);
        var scope = access.Scope();
        await access.CheckMosqueAsync(scope, mosqueId, ct);
        var result = await circles.ListAsync(scope, mosqueId, page, pageSize, search, isActive,
            gender == null ? null : (CircleGender)gender, levelId, teacherId, sortBy, descending, ct);
        int pages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
        return new(result.Items.Select(CircleMapping.Details).ToArray(), page, pageSize,
            result.TotalCount, pages, page < pages, page > 1);
    }

    public async Task<CircleDetails> GetAsync(Guid mosqueId, Guid id, CancellationToken ct) =>
        CircleMapping.Details(await access.GetAsync(access.Scope(), mosqueId, id, ct));

    public Task<CircleDetails> CreateAsync(Guid mosqueId, CreateCircle input, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            var schedules = CircleScheduleService.Validate(input.Schedules);
            TeacherEntry? teacher = input.TeacherId == null ? null :
                await access.LockTeacherAsync(scope, mosqueId, input.TeacherId.Value, ct);
            await access.LockMosqueAsync(scope, mosqueId, ct);
            if (teacher != null) teacher = await access.RefreshTeacherAsync(scope, mosqueId, teacher, ct);
            await access.ValidateLevelAsync(scope, mosqueId, input.LevelId, ct);
            var circle = new Circle
            {
                Id = Guid.NewGuid(), MosqueId = mosqueId, Name = Name(input.Name),
                Description = Description(input.Description), Gender = Gender(input.Gender),
                LevelId = input.LevelId, CreatedAt = access.Now, CreatedByUserId = scope.UserId
            };
            if (teacher != null) CircleAccess.ValidateTeacher(circle, teacher);
            circles.Add(circle);
            access.StartSuspension(circle, circle.CreatedAt);
            if (teacher != null)
                circles.AddAssignment(new CircleTeacherAssignment
                {
                    Id = Guid.NewGuid(), CircleId = circle.Id, MosqueId = mosqueId,
                    TeacherMosqueId = teacher.MembershipId, AssignedAt = access.Now, AssignedByUserId = scope.UserId
                });
            foreach (var schedule in schedules)
                circles.AddSchedule(new CircleSchedule
                {
                    Id = Guid.NewGuid(), CircleId = circle.Id, DayOfWeek = schedule.DayOfWeek,
                    StartTime = schedule.StartTime, EndTime = schedule.EndTime, IsActive = true,
                    CreatedAt = circle.CreatedAt, ValidFrom = circle.CreatedAt
                });
            access.Append(scope.UserId, circle, AuditAction.CircleCreated, ip, null,
                new CircleAudit(Name: circle.Name, Description: circle.Description, Gender: (int)circle.Gender,
                    LevelId: circle.LevelId, IsActive: circle.IsActive, TeacherId: input.TeacherId,
                    Schedules: schedules.Select(x => new AuditSchedule(x.DayOfWeek, x.StartTime, x.EndTime)).ToArray()));
            await work.SaveChangesAsync(ct);
            return CircleMapping.Details(circle);
        }, ct);

    public Task<CircleDetails> PatchAsync(Guid mosqueId, Guid id, uint version,
        IReadOnlyDictionary<string, object?> changes, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            await access.LockMosqueAsync(scope, mosqueId, ct);
            var circle = await access.LockAsync(scope, mosqueId, id, version, ct);
            var before = new Dictionary<string, object?>();
            var after = new Dictionary<string, object?>();
            foreach (var (field, value) in changes)
            {
                switch (field)
                {
                    case "name":
                        var name = Name(value as string);
                        if (name == circle.Name) break;
                        before[field] = circle.Name; after[field] = circle.Name = name;
                        break;
                    case "description":
                        if (value != null && value is not string) throw new CircleException(CircleError.InvalidInput);
                        var description = Description(value as string);
                        if (description == circle.Description) break;
                        before[field] = circle.Description; after[field] = circle.Description = description;
                        break;
                    case "gender":
                        if (value is not short number) throw new CircleException(CircleError.InvalidInput);
                        var gender = Gender(number);
                        if (gender == circle.Gender) break;
                        if (await circles.HasTeacherHistoryAsync(circle.Id, ct))
                            throw new CircleException(CircleError.Conflict, "لا يمكن تغيير الجنس بعد أول تعيين معلم.");
                        before[field] = circle.Gender; after[field] = circle.Gender = gender;
                        break;
                    case "levelId":
                        if (value != null && value is not Guid) throw new CircleException(CircleError.InvalidInput);
                        var levelId = value as Guid?;
                        if (levelId == circle.LevelId) break;
                        await access.ValidateLevelAsync(scope, mosqueId, levelId, ct);
                        before[field] = circle.LevelId; after[field] = circle.LevelId = levelId;
                        break;
                    default: throw new CircleException(CircleError.InvalidInput);
                }
            }
            if (after.Count > 0)
            {
                access.Touch(circle, scope.UserId);
                access.Append(scope.UserId, circle, AuditAction.CircleUpdated, ip, AuditContract.Changes<CircleAudit>(before), AuditContract.Changes<CircleAudit>(after));
                await work.SaveChangesAsync(ct);
            }
            return CircleMapping.Details(circle);
        }, ct);

    public Task SetActiveAsync(Guid mosqueId, Guid id, uint version, bool active, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            await access.LockMosqueAsync(scope, mosqueId, ct);
            var circle = await access.LockAsync(scope, mosqueId, id, version, ct);
            if (active)
            {
                var current = await circles.CurrentTeacherAsync(scope, mosqueId, id, ct);
                var teacher = current == null ? null : await teachers.GetAsync(scope, mosqueId, current.TeacherId, ct);
                if (teacher == null || !teacher.Account.IsActive || teacher.JoinedAt > access.Now ||
                    teacher.MembershipId != current!.Assignment.TeacherMosqueId || current.Assignment.AssignedAt > access.Now ||
                    (await circles.SchedulesAsync(scope, mosqueId, id, false, ct)).Count == 0)
                    throw new CircleException(CircleError.Conflict, "تفعيل الحلقة يتطلب معلماً فعالاً وموعداً أسبوعياً.");
                CircleAccess.ValidateTeacher(circle, teacher);
            }
            if (circle.IsActive == active) return false;
            if (active) await access.ResumeAsync(circle, scope.UserId, ip, ct);
            else access.Pause(circle, scope.UserId, null, ip);
            return true;
        }, ct);

    public Task DeleteAsync(Guid mosqueId, Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            await access.LockMosqueAsync(scope, mosqueId, ct);
            var circle = await access.LockAsync(scope, mosqueId, id, version, ct);
            if (await circles.HasTeacherHistoryAsync(id, ct))
                throw new CircleException(CircleError.Conflict, "الحلقة لها تاريخ تعيينات؛ أوقفها بدلاً من حذفها.");
            var schedules = await circles.SchedulesAsync(scope, mosqueId, id, false, ct);
            await circles.RemoveDraftSchedulesAsync(id, ct);
            circles.Remove(circle);
            access.Append(scope.UserId, circle, AuditAction.CircleDeleted, ip,
                new CircleAudit(Name: circle.Name, Description: circle.Description, Gender: (int)circle.Gender,
                    LevelId: circle.LevelId, IsActive: circle.IsActive,
                    Schedules: schedules.Select(x => new AuditSchedule(x.DayOfWeek, x.StartTime, x.EndTime)).ToArray()), null);
            return true;
        }, ct);

    private static string Name(string? value)
    {
        var name = value?.Trim();
        return !string.IsNullOrEmpty(name) && name.Length <= 150 ? name :
            throw new CircleException(CircleError.InvalidInput, "اسم الحلقة مطلوب وحدّه الأقصى 150 حرفاً.");
    }
    private static string? Description(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static CircleGender Gender(short value) => value is 1 or 2 ? (CircleGender)value :
        throw new CircleException(CircleError.InvalidInput);
}
