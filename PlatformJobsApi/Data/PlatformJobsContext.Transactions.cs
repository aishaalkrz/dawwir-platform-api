using Microsoft.EntityFrameworkCore;

namespace PlatformJobsApi.Data;

public partial class PlatformJobsContext
{
    // Own the operation's transaction, or isolate it with a savepoint in a caller transaction.
    public async Task<T> ExecuteAtomicAsync<T>(Func<Task<T>> operation)
    {
        await using var owned = Database.CurrentTransaction == null ? await Database.BeginTransactionAsync() : null;
        var transaction = owned ?? Database.CurrentTransaction!;
        var savepoint = "account_" + Guid.NewGuid().ToString("N")[..20];
        if (owned == null)
        {
            if (!transaction.SupportsSavepoints)
                throw new InvalidOperationException("Account operations require savepoint support inside a caller transaction.");
            await transaction.CreateSavepointAsync(savepoint);
        }
        try
        {
            var result = await operation();
            if (owned != null) await owned.CommitAsync();
            else await transaction.ReleaseSavepointAsync(savepoint);
            return result;
        }
        catch
        {
            try
            {
                if (owned != null) await owned.RollbackAsync();
                else await transaction.RollbackToSavepointAsync(savepoint);
            }
            finally
            {
                // A failed operation must not be accidentally re-saved through tracked entities.
                ChangeTracker.Clear();
            }
            throw;
        }
    }
}
