using Microsoft.Data.Sqlite;
using POS.Application.Common;
using POS.Core.Contracts;

namespace POS.Data.Persistence;

public static class SqliteTransactionRunner
{
    public static async Task<Result<T>> ExecuteImmediateAsync<T>(
        IDbConnectionFactory factory,
        Func<SqliteTransactionContext, CancellationToken, Task<Result<T>>> work,
        CancellationToken ct = default)
    {
        await using var conn = (SqliteConnection)factory.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var tx = conn.BeginTransaction(deferred: false);
        var context = new SqliteTransactionContext(conn, tx);
        Result<T> result;
        try
        {
            result = await work(context, ct).ConfigureAwait(false);
        }
        catch
        {
            try { await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(false); } catch { /* preserve original failure */ }
            throw;
        }

        if (!result.IsSuccess)
        {
            await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            return result;
        }

        try
        {
            await tx.CommitAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            try { await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(false); } catch { /* preserve original failure */ }
            throw;
        }
        return result;
    }

    public static async Task<Result> ExecuteImmediateAsync(
        IDbConnectionFactory factory,
        Func<SqliteTransactionContext, CancellationToken, Task<Result>> work,
        CancellationToken ct = default)
    {
        var result = await ExecuteImmediateAsync(
            factory,
            async (ctx, token) =>
            {
                var value = await work(ctx, token).ConfigureAwait(false);
                return value.IsSuccess
                    ? Result<int>.Success(0)
                    : Result<int>.Failure(value.Error!);
            },
            ct).ConfigureAwait(false);
        return result.IsSuccess ? Result.Success() : Result.Failure(result.Error!);
    }
}
