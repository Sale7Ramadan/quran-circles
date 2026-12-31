using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Enrollments;

namespace QuranCircles.BS.Features.Enrollments;

// Uses the membership operation's transaction; no independent save or commit.
public sealed class EnrollmentLifecycle(IEnrollmentRepository enrollments, EnrollmentAccess access)
{
    public async Task EndForMembershipAsync(Guid mosqueId, Guid studentId, Guid membershipId,
        Guid actor, DateTime endedAt, IPAddress? ip, CancellationToken ct)
    {
        var row = await enrollments.OpenForMembershipAsync(membershipId, ct);
        if (row == null) return;
        if (row.MosqueId != mosqueId || endedAt < row.EnrolledAt)
            throw new EnrollmentException(EnrollmentError.Conflict);
        enrollments.End(row, actor, endedAt);
        access.Append(actor, row, AuditAction.StudentEnrollmentEnded, ip,
            new EnrollmentAudit(),
            new EnrollmentAudit(StudentId: studentId, MembershipId: membershipId, CircleId: row.CircleId,
                    EndedAt: endedAt, Reason: "StudentMembershipEnded"));
    }
}
