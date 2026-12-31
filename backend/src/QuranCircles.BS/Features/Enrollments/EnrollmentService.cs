using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Enrollments;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.BS.Features.Enrollments;

public sealed class EnrollmentService(IEnrollmentRepository enrollments, ICircleRepository circles,
    EnrollmentAccess access, IUnitOfWork work)
{
    public async Task<CurrentEnrollmentResponse> CurrentAsync(Guid mosqueId, Guid studentId, CancellationToken ct)
    {
        var scope = access.Scope();
        if (!await enrollments.HasStudentMembershipAsync(scope, mosqueId, studentId, ct))
            throw new EnrollmentException(EnrollmentError.Missing);
        var entry = await enrollments.CurrentAsync(scope, mosqueId, studentId, ct);
        return new(entry == null ? null : EnrollmentMapping.Details(entry));
    }

    public async Task<EnrollmentListResponse> HistoryAsync(Guid mosqueId, Guid studentId,
        int page, int pageSize, CancellationToken ct)
    {
        EnrollmentAccess.Page(page, pageSize);
        var scope = access.Scope();
        if (!await enrollments.HasStudentMembershipAsync(scope, mosqueId, studentId, ct))
            throw new EnrollmentException(EnrollmentError.Missing);
        return EnrollmentMapping.List(await enrollments.HistoryAsync(scope, mosqueId, studentId,
            page, pageSize, ct), page, pageSize);
    }

    public Task<EnrollmentDetails> CreateAsync(Guid mosqueId, Guid studentId, Guid circleId,
        IPAddress? ip, CancellationToken ct) => access.TransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            return await CreateWithinTransactionAsync(scope, mosqueId, studentId, circleId, ip, ct);
        }, ct);

    // The caller owns the transaction and has locked/revalidated the acting administrator.
    internal async Task<EnrollmentDetails> CreateWithinTransactionAsync(
        MosqueScope scope, Guid mosqueId, Guid studentId,
        Guid circleId, IPAddress? ip, CancellationToken ct)
    {
        if (circleId == Guid.Empty) throw new EnrollmentException(EnrollmentError.InvalidInput);
        var student = await access.LockStudentAsync(scope, mosqueId, studentId, ct);
        access.ValidateStudent(student);
        var circle = await circles.LockAsync(scope, mosqueId, circleId, ct)
            ?? throw new EnrollmentException(EnrollmentError.Missing);
        EnrollmentAccess.ValidateCircle(student, circle);
        if (await enrollments.OpenForStudentAsync(studentId, ct) != null)
            throw new EnrollmentException(EnrollmentError.Conflict, "الطالب مسجل حالياً في حلقة.");
        var now = access.Now;
        var enrollment = new StudentEnrollment
        {
            Id = Guid.NewGuid(), StudentMosqueId = student.MembershipId, CircleId = circleId,
            MosqueId = mosqueId, EnrolledAt = now, EnrolledByUserId = scope.UserId
        };
        enrollments.Add(enrollment);
        access.Append(scope.UserId, enrollment, AuditAction.StudentEnrolled, ip, null,
            new EnrollmentAudit(StudentId: studentId, MembershipId: student.MembershipId,
                CircleId: circleId, EnrolledAt: now));
        await work.SaveChangesAsync(ct);
        return EnrollmentMapping.Details(await enrollments.GetAsync(scope, mosqueId, studentId, enrollment.Id, ct)
            ?? throw new EnrollmentException(EnrollmentError.Missing));
    }

    public Task EndAsync(Guid mosqueId, Guid studentId, Guid enrollmentId, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            var entry = await access.LockRecordAsync(scope, mosqueId, studentId, enrollmentId, ct);
            var enrollment = entry.Enrollment;
            if (enrollment.EndedAt != null) return false;
            var now = access.Now;
            if (now < enrollment.EnrolledAt) throw new EnrollmentException(EnrollmentError.Conflict);
            enrollments.End(enrollment, scope.UserId, now);
            access.Append(scope.UserId, enrollment, AuditAction.StudentEnrollmentEnded, ip,
                new EnrollmentAudit(),
                new EnrollmentAudit(StudentId: studentId, MembershipId: enrollment.StudentMosqueId,
                    CircleId: enrollment.CircleId, EndedAt: now, Reason: "EnrollmentEnded"));
            return true;
        }, ct);

    public Task<EnrollmentDetails> TransferAsync(Guid mosqueId, Guid studentId, Guid expectedEnrollmentId,
        Guid targetCircleId, string? reason, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            if (expectedEnrollmentId == Guid.Empty || targetCircleId == Guid.Empty || reason?.Length > 500)
                throw new EnrollmentException(EnrollmentError.InvalidInput);
            var scope = await access.LockActorAsync(ct);
            var student = await access.LockStudentAsync(scope, mosqueId, studentId, ct);
            access.ValidateStudent(student);
            var previous = await enrollments.OpenForStudentAsync(studentId, ct);
            if (previous == null || previous.Id != expectedEnrollmentId ||
                previous.StudentMosqueId != student.MembershipId || previous.MosqueId != mosqueId)
                throw new EnrollmentException(EnrollmentError.Conflict, "تغيّر تسجيل الطالب؛ اقرأ التسجيل الحالي أولاً.");
            if (previous.CircleId == targetCircleId)
                throw new EnrollmentException(EnrollmentError.Conflict, "الطالب في الحلقة المطلوبة بالفعل.");
            Circle? target = null;
            foreach (var id in new[] { previous.CircleId, targetCircleId }.Order())
            {
                var circle = await circles.LockAsync(scope, mosqueId, id, ct)
                    ?? throw new EnrollmentException(EnrollmentError.Missing);
                if (id == targetCircleId) target = circle;
            }
            EnrollmentAccess.ValidateCircle(student, target!);
            var now = access.Now;
            if (now < previous.EnrolledAt) throw new EnrollmentException(EnrollmentError.Conflict);
            enrollments.End(previous, scope.UserId, now);
            // Close the old period before inserting the new one. The transaction owns both saves.
            await work.SaveChangesAsync(ct);
            var next = new StudentEnrollment
            {
                Id = Guid.NewGuid(), StudentMosqueId = student.MembershipId, MosqueId = mosqueId,
                CircleId = targetCircleId, EnrolledAt = now, EnrolledByUserId = scope.UserId
            };
            enrollments.Add(next);
            access.Append(scope.UserId, next, AuditAction.StudentTransferred, ip,
                new EnrollmentAudit(EnrollmentId: previous.Id, CircleId: previous.CircleId,
                    EndedAt: null),
                new EnrollmentAudit(PreviousEnrollmentId: previous.Id, EnrollmentId: next.Id,
                    StudentId: studentId, MembershipId: student.MembershipId,
                    CircleId: targetCircleId, EnrolledAt: now, SourceEndedAt: now,
                    Reason: string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()));
            await work.SaveChangesAsync(ct);
            return EnrollmentMapping.Details(await enrollments.GetAsync(scope, mosqueId, studentId, next.Id, ct)
                ?? throw new EnrollmentException(EnrollmentError.Missing));
        }, ct);
}
