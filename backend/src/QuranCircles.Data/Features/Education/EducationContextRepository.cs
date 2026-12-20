using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Education;

internal sealed class EducationContextRepository(QuranCirclesDbContext db, EducationQueries queries) : IEducationContextRepository
{
    public Task<EducationContextData?> CurrentAsync(Guid mosqueId, Guid studentId, CancellationToken ct) =>
        queries.Contexts.SingleOrDefaultAsync(c => c.MosqueId == mosqueId && c.StudentId == studentId &&
            c.EnrollmentEndedAt == null && c.AssignmentEndedAt == null &&
            c.MembershipEndedAt == null && c.MembershipStatus == 1, ct);

    public async Task LockAsync(Guid mosqueId, Guid studentId, Guid circleId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction == null) throw new InvalidOperationException("Education writes require a transaction.");
        await db.Database.ExecuteSqlAsync($"""SELECT "Id" FROM "Mosques" WHERE "Id" = {mosqueId} FOR UPDATE""", ct);
        await db.Database.ExecuteSqlAsync($"""SELECT "Id" FROM "Students" WHERE "Id" = {studentId} FOR UPDATE""", ct);
        await db.Database.ExecuteSqlAsync($"""SELECT "Id" FROM "Circles" WHERE "Id" = {circleId} AND "MosqueId" = {mosqueId} FOR UPDATE""", ct);
    }

}
