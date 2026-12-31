using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Circles;

public sealed class CircleTeacherService(ICircleRepository circles, CircleAccess access,
    CircleLifecycle lifecycle, IUnitOfWork work)
{
    public async Task<CircleTeacherResponse> GetAsync(Guid mosqueId, Guid id, CancellationToken ct)
    {
        var scope = access.Scope();
        var circle = await access.GetAsync(scope, mosqueId, id, ct);
        var entry = await circles.CurrentTeacherAsync(scope, mosqueId, id, ct);
        return new(circle.Version, entry == null ? null : CircleMapping.Teacher(entry));
    }

    public async Task<CircleTeacherHistoryResponse> HistoryAsync(Guid mosqueId, Guid id, int page, int pageSize, CancellationToken ct)
    {
        CircleAccess.Page(page, pageSize);
        var scope = access.Scope();
        await access.GetAsync(scope, mosqueId, id, ct);
        var result = await circles.TeacherHistoryAsync(scope, mosqueId, id, page, pageSize, ct);
        int pages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
        return new(result.Items.Select(CircleMapping.Teacher).ToArray(), page, pageSize,
            result.TotalCount, pages, page < pages, page > 1);
    }

    public Task<CircleTeacherResponse> ReplaceAsync(Guid mosqueId, Guid id, uint version, Guid teacherId,
        IPAddress? ip, CancellationToken ct) => access.TransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            await access.GetAsync(scope, mosqueId, id, ct);
            var teacher = await access.LockTeacherAsync(scope, mosqueId, teacherId, ct);
            await access.LockMosqueAsync(scope, mosqueId, ct);
            teacher = await access.RefreshTeacherAsync(scope, mosqueId, teacher, ct);
            var circle = await access.LockAsync(scope, mosqueId, id, version, ct);
            CircleAccess.ValidateTeacher(circle, teacher);
            var old = await circles.CurrentAssignmentAsync(id, ct);
            if (old?.TeacherMosqueId != teacher.MembershipId)
            {
                var now = access.Now;
                if (old != null)
                {
                    lifecycle.EndAssignment(circle, old, scope.UserId, now, ip, "TeacherReplaced");
                    // Close the old period before inserting, to satisfy the partial unique index.
                    await work.SaveChangesAsync(ct);
                }
                var assignment = new CircleTeacherAssignment
                {
                    Id = Guid.NewGuid(), CircleId = id, MosqueId = mosqueId, TeacherMosqueId = teacher.MembershipId,
                    AssignedAt = now, AssignedByUserId = scope.UserId
                };
                circles.AddAssignment(assignment);
                access.Touch(circle, scope.UserId);
                access.Append(scope.UserId, circle, AuditAction.CircleTeacherAssigned, ip, null,
                    new AssignmentAudit(CircleId: id, TeacherId: teacherId, TeacherMosqueId: teacher.MembershipId,
                        AssignedAt: now), assignment.Id);
                await work.SaveChangesAsync(ct);
            }
            var entry = await circles.CurrentTeacherAsync(scope, mosqueId, id, ct) ?? throw new CircleException(CircleError.Missing);
            return new CircleTeacherResponse(circle.Version, CircleMapping.Teacher(entry));
        }, ct);

    public Task EndAsync(Guid mosqueId, Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            await access.LockMosqueAsync(scope, mosqueId, ct);
            var circle = await access.LockAsync(scope, mosqueId, id, version, ct);
            var assignment = await circles.CurrentAssignmentAsync(id, ct);
            if (assignment == null) return false;
            var now = access.Now;
            lifecycle.EndAssignment(circle, assignment, scope.UserId, now, ip, "TeacherRemoved");
            access.Pause(circle, scope.UserId, "TeacherRemoved", ip, now);
            return true;
        }, ct);
}
