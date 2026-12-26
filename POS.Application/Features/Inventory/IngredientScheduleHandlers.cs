using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
using POS.Core.Models;

namespace POS.Application.Features.Inventory;

public sealed record RecurringImportResult(int Saved, IReadOnlyList<string> Errors);

public sealed class GetIngredientSchedulesHandler(IIngredientScheduleRepository repo)
{
    public async Task<Result<IReadOnlyList<IngredientImportSchedule>>> HandleAsync(CancellationToken ct = default)
    {
        var list = await repo.GetAllAsync(ct).ConfigureAwait(false);
        return Result<IReadOnlyList<IngredientImportSchedule>>.Success(list);
    }
}

public sealed class SaveIngredientScheduleHandler(
    IIngredientScheduleRepository schedules,
    IIngredientRepository ingredients,
    IFinanceRepository finance,
    IBusinessClock clock)
{
    public async Task<Result> HandleAsync(int entryId, CancellationToken ct = default)
    {
        var entries = await ingredients.GetIngredientsAsync(null, null, ct).ConfigureAwait(false);
        var entry = entries.FirstOrDefault(e => e.Id == entryId);
        if (entry?.IngredientId is not int ingredientId)
            return Result.Failure(new Error("not_found", "Không tìm thấy nguyên liệu của lần nhập."));
        if (entry.Quantity <= 0m || string.IsNullOrWhiteSpace(entry.Unit))
            return Result.Failure(new Error("validation", "Lần nhập chưa có số lượng/đơn vị để lặp lại."));
        var today = clock.BusinessToday().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var linked = await finance.GetFinanceByIngredientEntryIdAsync(entryId, ct).ConfigureAwait(false);
        var schedule = new IngredientImportSchedule
        {
            IngredientId = ingredientId,
            Quantity = entry.Quantity,
            Unit = entry.Unit,
            UnitPrice = entry.UnitPrice,
            TotalPrice = entry.TotalPrice > 0m ? entry.TotalPrice : entry.Quantity * entry.UnitPrice,
            Supplier = entry.Supplier,
            Note = entry.Note,
            Brand = entry.Brand,
            PostToFinance = linked is not null,
            Active = true,
            LastRunDate = string.Equals(entry.PurchaseDate, today, StringComparison.Ordinal) ? today : null
        };
        await schedules.UpsertAsync(schedule, ct).ConfigureAwait(false);
        return Result.Success();
    }
}

public sealed class DeleteIngredientScheduleHandler(IIngredientScheduleRepository repo)
{
    public async Task<Result> HandleAsync(int ingredientId, CancellationToken ct = default)
    {
        if (ingredientId <= 0) return Result.Failure(new Error("not_found", "Không tìm thấy lịch nhập."));
        await repo.DeleteByIngredientIdAsync(ingredientId, ct).ConfigureAwait(false);
        return Result.Success();
    }
}

public sealed class SaveDueImportsHandler(
    IIngredientScheduleRepository schedules,
    SaveIngredientHandler saveIngredient,
    IBusinessClock clock)
{
    public async Task<Result<RecurringImportResult>> HandleAsync(CancellationToken ct = default)
    {
        var today = clock.BusinessToday().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var all = await schedules.GetAllAsync(ct).ConfigureAwait(false);
        var due = all.Where(s => s.Active && !string.Equals(s.LastRunDate, today, StringComparison.Ordinal) && s.Quantity > 0m).ToList();
        var saved = 0;
        var errors = new List<string>();
        foreach (var schedule in due)
        {
            var result = await saveIngredient.HandleAsync(new SaveIngredientRequest(
                null, schedule.ItemName, schedule.Unit, schedule.Quantity, schedule.UnitPrice, schedule.TotalPrice,
                today, null, schedule.Note, Supplier: schedule.Supplier, PostToFinance: schedule.PostToFinance, Brand: schedule.Brand), ct).ConfigureAwait(false);
            if (result.IsSuccess)
            {
                await schedules.MarkRunAsync(schedule.Id, today, ct).ConfigureAwait(false);
                saved++;
            }
            else
            {
                errors.Add($"{schedule.ItemName}: {result.Error!.Message}");
            }
        }
        return Result<RecurringImportResult>.Success(new RecurringImportResult(saved, errors));
    }
}
