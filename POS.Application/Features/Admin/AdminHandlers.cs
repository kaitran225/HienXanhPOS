using POS.Application.Common;

namespace POS.Application.Features.Admin;

public sealed record AdminForeignKey(string FromColumn, string ToTable, string ToColumn);
public sealed record AdminSchemaTable(
    string Name,
    IReadOnlyList<string> Columns,
    IReadOnlyList<AdminForeignKey>? ForeignKeys = null);
public sealed record AdminQueryResult(
    IReadOnlyList<string> Columns,
    IReadOnlyList<object?[]> Rows,
    int RowCount,
    bool Truncated,
    string? TruncationReason);

public interface IAdminQueryStore
{
    Task<Result<IReadOnlyList<AdminSchemaTable>>> GetSchemaAsync(CancellationToken ct = default);
    Task<Result<AdminQueryResult>> RunReadOnlyAsync(string sql, int maxRows = 500, int timeoutSeconds = 5, CancellationToken ct = default);
}

public sealed class AdminQueryService(IAdminQueryStore store)
{
    public Task<Result<IReadOnlyList<AdminSchemaTable>>> GetSchemaAsync(CancellationToken ct = default) => store.GetSchemaAsync(ct);
    public Task<Result<AdminQueryResult>> RunReadOnlyAsync(string sql, CancellationToken ct = default) =>
        store.RunReadOnlyAsync(sql, 500, 5, ct);
}
