using QuranCircles.BS.Features.Audit;
using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Enrollments;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.EducationLevels;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence;
using static QuranCircles.BS.Features.Accounts.IdentityResultGuard;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.BS.Features.Students;

public sealed class StudentService(IStudentRepository students, IAccountRepository users,
    IMosqueRepository mosques, IEducationLevelRepository levels, ISessionRepository sessions,
    AuditService audit, IUnitOfWork work, ICurrentUser current, TimeProvider clock, EnrollmentService enrollments)
{
    private static readonly HashSet<string> SyrianGovernorates = new(StringComparer.Ordinal)
    {
        "دمشق", "ريف دمشق", "حلب", "إدلب", "حمص", "حماة", "اللاذقية", "طرطوس",
        "درعا", "السويداء", "القنيطرة", "دير الزور", "الحسكة", "الرقة"
    };

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<StudentListResponse> ListAsync(Guid mosqueId, int page, int pageSize, string? search,
        bool? isActive, short? gender, int? educationLevelId, Guid? circleId, Guid? levelId, short? status, string? country,
        bool unenrolledOnly, string sortBy, bool descending, CancellationToken ct)
    {
        var scope = Scope(current.Session.UserId, current.Session.Role);
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue ||
            sortBy is not ("fullName" or "createdAt") || (gender.HasValue && gender is not (1 or 2)) ||
            (status.HasValue && status is not (1 or 2)) || educationLevelId < 1 ||
            circleId == Guid.Empty || levelId == Guid.Empty)
            throw new StudentException(StudentError.InvalidInput);
        if (await mosques.GetAsync(scope, mosqueId, ct) is null) throw new StudentException(StudentError.Missing);
        var result = await students.ListAsync(scope, mosqueId, page, pageSize, search, isActive,
            gender.HasValue ? (StudentGender)gender.Value : null, educationLevelId, circleId, levelId,
            status.HasValue ? (StudentMembershipStatus)status.Value : null, country, unenrolledOnly, sortBy, descending, ct);
        int pages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
        return new StudentListResponse(result.Items.Select(StudentMapping.Details).ToArray(),
            page, pageSize, result.TotalCount, pages, page < pages, page > 1);
    }

    public async Task<StudentDetails> GetAsync(Guid mosqueId, Guid studentId, CancellationToken ct) =>
        StudentMapping.Details(await students.GetAsync(Scope(current.Session.UserId, current.Session.Role),
            mosqueId, studentId, ct) ?? throw new StudentException(StudentError.Missing));

    public async Task<StudentDetails> ProfileAsync(CancellationToken ct)
    {
        if (current.Session.Role != "Student") throw new AccountException(AccountError.Forbidden);
        return StudentMapping.Details(await students.GetOwnAsync(current.Session.UserId, ct)
            ?? throw new StudentException(StudentError.Missing));
    }

    public Task<StudentDetails> CreateAsync(Guid mosqueId, CreateStudent input, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await LockActorAsync(ct);
            if (await mosques.LockAsync(scope, mosqueId, ct) is null) throw new StudentException(StudentError.Missing);
            if (input.Gender is not (1 or 2) || input.CircleId == Guid.Empty)
                throw new StudentException(StudentError.InvalidInput);
            var country = Country(input.Country);
            var student = new Student
            {
                Id = Guid.NewGuid(), FullName = Name(input.FullName, 200),
                FatherName = Name(input.FatherName, 100), MotherName = Name(input.MotherName, 100),
                Gender = (StudentGender)input.Gender, BirthYear = BirthYear(input.BirthYear),
                Country = country, Governorate = Governorate(country, input.Governorate),
                EducationLevelId = input.EducationLevelId, CreatedAt = Now
            };
            await CheckLevelAsync(student.EducationLevelId, ct);
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(), UserName = input.UserName, PhoneNumber = AccountPhone.Normalize(input.PhoneNumber),
                IsActive = true, CreatedAt = Now
            };
            student.UserId = user.Id;
            Ensure(await users.CreateAsync(user, input.Password));
            Ensure(await users.AssignRoleAsync(user, "Student"));
            students.Add(student);
            var membership = new StudentMosqueMembership
            {
                Id = Guid.NewGuid(), StudentId = student.Id, MosqueId = mosqueId,
                JoinedAt = Now, CreatedByUserId = scope.UserId, Status = StudentMembershipStatus.Active
            };
            students.AddMembership(membership);
            Append(scope.UserId, mosqueId, student.Id, AuditAction.StudentCreated, ip, null,
                new Dictionary<string, object?>
                {
                    ["userId"] = user.Id, ["userName"] = user.UserName, ["fullName"] = student.FullName,
                    ["fatherName"] = student.FatherName, ["motherName"] = student.MotherName,
                    ["gender"] = input.Gender, ["birthYear"] = student.BirthYear, ["country"] = student.Country,
                    ["governorate"] = student.Governorate, ["educationLevelId"] = student.EducationLevelId,
                    ["phoneNumber"] = user.PhoneNumber,
                    ["membershipId"] = membership.Id, ["joinedAt"] = membership.JoinedAt, ["status"] = 1
                });
            await work.SaveChangesAsync(ct);
            if (input.CircleId is { } circleId)
                await enrollments.CreateWithinTransactionAsync(scope, mosqueId, student.Id, circleId, ip, ct);
            return StudentMapping.Details(await students.GetAsync(scope, mosqueId, student.Id, ct)
                ?? throw new StudentException(StudentError.Missing));
        }, ct);

    public Task<StudentDetails> PatchAsync(Guid mosqueId, Guid studentId, string? version,
        IReadOnlyDictionary<string, object?> changes, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await LockActorAsync(ct);
            var visible = await students.GetAsync(scope, mosqueId, studentId, ct)
                ?? throw new StudentException(StudentError.Missing);
            var user = await users.LockUserAsync(visible.Account.UserId, ct)
                ?? throw new StudentException(StudentError.Missing);
            if (await mosques.LockAsync(scope, mosqueId, ct) is null ||
                await users.RoleAsync(user.Id, ct) != "Student")
                throw new StudentException(StudentError.Missing);
            visible = await students.GetAsync(scope, mosqueId, studentId, ct)
                ?? throw new StudentException(StudentError.Missing);
            if (!scope.IsSuperAdmin && visible.Status != StudentMembershipStatus.Active)
                throw new AccountException(AccountError.Forbidden);
            var student = await students.LockAsync(studentId, ct) ?? throw new StudentException(StudentError.Missing);
            if (!string.Equals(version, user.ConcurrencyStamp, StringComparison.Ordinal))
                throw new StudentException(StudentError.Conflict);

            var before = new Dictionary<string, object?>();
            var after = new Dictionary<string, object?>();
            foreach (var (field, value) in changes)
            {
                // Resolve the governorate after applying any country change.
                if (field == "governorate") continue;
                object? oldValue = field switch
                {
                    "fullName" => student.FullName,
                    "fatherName" => student.FatherName,
                    "motherName" => student.MotherName,
                    "birthYear" => student.BirthYear,
                    "country" => student.Country,
                    "educationLevelId" => student.EducationLevelId,
                    "userName" => user.UserName,
                    "phoneNumber" => user.PhoneNumber,
                    _ => throw new StudentException(StudentError.InvalidInput)
                };
                object? newValue = field switch
                {
                    "fullName" => Name(value as string, 200),
                    "fatherName" or "motherName" => Name(value as string, 100),
                    "birthYear" => value is short year ? BirthYear(year) : throw new StudentException(StudentError.InvalidInput),
                    "country" => Country(value as string),
                    "educationLevelId" => value is int levelId && levelId > 0 ? levelId : throw new StudentException(StudentError.InvalidInput),
                    "phoneNumber" => AccountPhone.Normalize(value as string),
                    _ => value as string
                };
                if (Equals(oldValue, newValue)) continue;
                if (field == "educationLevelId") await CheckLevelAsync((int)newValue!, ct);
                before[field] = oldValue;
                after[field] = newValue;
                switch (field)
                {
                    case "fullName": student.FullName = (string)newValue!; break;
                    case "fatherName": student.FatherName = (string)newValue!; break;
                    case "motherName": student.MotherName = (string)newValue!; break;
                    case "birthYear": student.BirthYear = (short)newValue!; break;
                    case "country": student.Country = (string?)newValue; break;
                    case "educationLevelId": student.EducationLevelId = (int)newValue!; break;
                    case "userName": user.UserName = (string?)newValue; break;
                    case "phoneNumber": user.PhoneNumber = (string?)newValue; break;
                }
            }
            var governorate = changes.TryGetValue("governorate", out var requestedGovernorate)
                ? Governorate(student.Country, requestedGovernorate as string)
                : IsSyria(student.Country) ? student.Governorate : null;
            if (governorate != student.Governorate)
            {
                before["governorate"] = student.Governorate;
                after["governorate"] = governorate;
                student.Governorate = governorate;
            }
            if (after.Count > 0)
            {
                student.UpdatedAt = user.UpdatedAt = Now;
                Ensure(await users.UpdateAsync(user));
                if (after.ContainsKey("userName"))
                    await sessions.RevokeAsync(user.Id, null, null, "UserNameChanged", Now, ct);
                Append(scope.UserId, mosqueId, studentId, AuditAction.StudentUpdated, ip, before, after);
                await work.SaveChangesAsync(ct);
            }
            return StudentMapping.Details(await students.GetAsync(scope, mosqueId, studentId, ct)
                ?? throw new StudentException(StudentError.Missing));
        }, ct);

    private async Task CheckLevelAsync(int id, CancellationToken ct)
    {
        if (id < 1) throw new StudentException(StudentError.InvalidInput);
        var level = await levels.LockAsync(id, ct) ?? throw new StudentException(StudentError.Missing);
        if (!level.IsActive) throw new StudentException(StudentError.Conflict, "التحصيل الدراسي موقوف ولا يمكن اختياره.");
    }

    private async Task<MosqueScope> LockActorAsync(CancellationToken ct)
    {
        await users.LockAssignmentsAsync(ct);
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        return Scope(live.UserId, live.Role);
    }

    private static MosqueScope Scope(Guid userId, string role)
    {
        if (role is not (Roles.SuperAdmin or "MosqueAdmin")) throw new AccountException(AccountError.Forbidden);
        return new MosqueScope(userId, role == Roles.SuperAdmin);
    }

    private short BirthYear(short year) => year >= 1900 && year <= Now.Year ? year :
        throw new StudentException(StudentError.InvalidInput, "سنة الميلاد من 1900 حتى السنة الحالية.");

    private static string Name(string? value, int max)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > max) throw new StudentException(StudentError.InvalidInput);
        return name;
    }

    private static string? Country(string? value)
    {
        var country = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (country?.Length > 100) throw new StudentException(StudentError.InvalidInput);
        return country;
    }

    private static bool IsSyria(string? country) =>
        country is "سوريا" or "سورية" || string.Equals(country, "Syria", StringComparison.OrdinalIgnoreCase);

    private static string? Governorate(string? country, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var governorate = value.Trim();
        if (!IsSyria(country) || !SyrianGovernorates.Contains(governorate))
            throw new StudentException(StudentError.InvalidInput, "اختر محافظة من القائمة أو اتركها فارغة.", "governorate");
        return governorate;
    }

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new StudentException(StudentError.Conflict); }
        catch (ConstraintConflictException) { throw new StudentException(StudentError.Conflict); }
    }

    private void Append(Guid actor, Guid mosqueId, Guid studentId, AuditAction action, IPAddress? ip,
        Dictionary<string, object?>? before, Dictionary<string, object?> after) =>
        audit.Append(actor, mosqueId, action, "Student", studentId.ToString(), ip,
            AuditContract.Changes<StudentAudit>(before), AuditContract.Changes<StudentAudit>(after),
            studentId, after.GetValueOrDefault("fullName") as string);
}
