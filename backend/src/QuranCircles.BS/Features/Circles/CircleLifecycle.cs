using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Circles;

namespace QuranCircles.BS.Features.Circles;

// Participates in the caller's existing transaction; never commits independently.
public sealed class CircleLifecycle(ICircleRepository circles, CircleAccess access)
{
    public void EndAssignment(Circle circle, CircleTeacherAssignment assignment, Guid actor,
        DateTime endedAt, IPAddress? ip, string reason)
    {
        if (endedAt < assignment.AssignedAt) throw new CircleException(CircleError.Conflict);
        assignment.EndedAt = endedAt;
        access.Touch(circle, actor);
        access.Append(actor, circle, AuditAction.CircleTeacherAssignmentEnded, ip,
            new AssignmentAudit(),
            new AssignmentAudit(EndedAt: endedAt, Reason: reason, CircleId: circle.Id), assignment.Id);
    }

    public async Task EndForMembershipAsync(Guid mosqueId, Guid membershipId, Guid actor,
        DateTime endedAt, IPAddress? ip, CancellationToken ct)
    {
        var roots = await circles.LockForMembershipAsync(mosqueId, membershipId, ct);
        if (roots.Count == 0) return;
        var assignments = await circles.AssignmentsForMembershipAsync(membershipId, ct);
        var byCircle = assignments.ToDictionary(a => a.CircleId);
        foreach (var circle in roots)
        {
            EndAssignment(circle, byCircle[circle.Id], actor, endedAt, ip, "TeacherMembershipEnded");
            access.Pause(circle, actor, "TeacherMembershipEnded", ip, endedAt);
        }
    }

    public async Task PauseForTeacherAccountAsync(Guid userId, Guid? mosqueId, Guid actor,
        IPAddress? ip, CancellationToken ct)
    {
        foreach (var circle in await circles.LockForTeacherUserAsync(userId, mosqueId, ct))
            access.Pause(circle, actor, "TeacherAccountDeactivated", ip);
    }
}
