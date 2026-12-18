namespace QuranCircles.Data.Persistence;

public interface IUnitOfWork
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> operation, CancellationToken ct);
}

internal sealed class UnitOfWork(QuranCirclesDbContext db) : IUnitOfWork
{
    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        // UserManager may call SaveChanges before the use case has finished.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var result = await operation();
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return result;
    }
}
