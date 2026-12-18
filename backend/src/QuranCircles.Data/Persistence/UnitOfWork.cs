using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace QuranCircles.Data.Persistence;

public interface IUnitOfWork
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> operation, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

internal sealed class UnitOfWork(QuranCirclesDbContext db) : IUnitOfWork
{
    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        // UserManager may call SaveChanges before the use case has finished.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var result = await operation();
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new ConstraintConflictException();
        }
    }

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
