using Microsoft.Data.Sqlite;

namespace POS.Data.Persistence;

public static class SqliteRetry
{
    public static async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct, int maxAttempts = 3)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await operation(ct).ConfigureAwait(false);
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode is 5 or 6 && attempt < maxAttempts)
            {
                var delay = attempt == 1 ? 50 : attempt == 2 ? 100 : 200;
                delay += Random.Shared.Next(0, 25);
                await Task.Delay(delay, ct).ConfigureAwait(false);
            }
        }
    }
}
