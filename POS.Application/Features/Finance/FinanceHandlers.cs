using System.Globalization;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
using POS.Core.Models;

namespace POS.Application.Features.Finance;

public sealed record FinancePageDto(
    IReadOnlyList<FinanceEntry> Entries,
    decimal Income,
    decimal Expense,
    decimal Balance,
    decimal Capital = 0m);

public sealed class GetFinanceHandler(IFinanceRepository repo)
{
    public async Task<Result<FinancePageDto>> HandleAsync(string? from, string? to, CancellationToken ct = default)
    {
        var entries = await repo.GetFinanceAsync(from, to, ct).ConfigureAwait(false);
        var income = entries.Where(e => !string.Equals(e.EntryKind, "capital", StringComparison.OrdinalIgnoreCase)).Sum(e => e.Income);
        var capital = entries.Where(e => string.Equals(e.EntryKind, "capital", StringComparison.OrdinalIgnoreCase)).Sum(e => e.Income);
        var expense = entries.Sum(e => e.Expense);
        return Result<FinancePageDto>.Success(new FinancePageDto(entries, income, expense, income - expense, capital));
    }
}

public sealed record SaveFinanceRequest(
    int? Id,
    string? EntryDate,
    string? Description,
    decimal Income,
    decimal Expense,
    string? Note,
    string? EntryKind = null);

public sealed class SaveFinanceHandler(IFinanceRepository repo, IBusinessClock clock)
{
    public async Task<Result<int>> HandleAsync(SaveFinanceRequest request, CancellationToken ct = default)
    {
        var date = string.IsNullOrWhiteSpace(request.EntryDate)
            ? clock.BusinessToday().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : request.EntryDate.Trim();
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            return Result<int>.Failure(new Error("validation", "Ngày không hợp lệ."));
        if (string.IsNullOrWhiteSpace(request.Description))
            return Result<int>.Failure(new Error("validation", "Diễn giải không được trống."));
        if (request.Income < 0 || request.Expense < 0)
            return Result<int>.Failure(new Error("validation", "Thu chi không được âm."));
        if (request.Income == 0 && request.Expense == 0)
            return Result<int>.Failure(new Error("validation", "Thu hoặc chi phải lớn hơn 0."));
        if (request.Id.HasValue)
        {
            var all = await repo.GetFinanceAsync(null, null, ct).ConfigureAwait(false);
            if (all.All(e => e.Id != request.Id.Value))
                return Result<int>.Failure(new Error("not_found", "Không tìm thấy dòng thu chi."));
        }
        var kind = request.Income > 0m && string.Equals(request.EntryKind, "capital", StringComparison.OrdinalIgnoreCase) ? "capital" : "normal";
        var entry = new FinanceEntry
        {
            Id = request.Id ?? 0,
            EntryDate = date,
            Description = request.Description.Trim(),
            Income = request.Income,
            Expense = request.Expense,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            EntryKind = kind
        };
        if (entry.Id == 0) await repo.AddFinanceAsync(entry, ct).ConfigureAwait(false);
        else await repo.UpdateFinanceAsync(entry, ct).ConfigureAwait(false);
        return Result<int>.Success(entry.Id);
    }
}

public sealed class DeleteFinanceHandler(IFinanceRepository repo)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        var all = await repo.GetFinanceAsync(null, null, ct).ConfigureAwait(false);
        if (all.All(e => e.Id != id)) return Result.Failure(new Error("not_found", "Không tìm thấy dòng thu chi."));
        await repo.DeleteFinanceAsync(id, ct).ConfigureAwait(false);
        return Result.Success();
    }
}
