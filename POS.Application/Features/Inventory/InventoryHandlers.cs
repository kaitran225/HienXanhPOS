using System.Globalization;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Application.Features.Inventory;

public sealed record InventoryDto(
    IReadOnlyList<IngredientEntry> Ingredients,
    IReadOnlyList<IngredientCatalogItem> Catalog);

public sealed record SaveIngredientRequest(
    int? Id,
    string? ItemName,
    string? Unit,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    string? PurchaseDate,
    string? ExpiryDate,
    string? Note,
    string? ProductionDate = null,
    string? OpenedDate = null,
    string? UsedDate = null,
    string? FinishedDate = null,
    string? UseReason = null,
    string? Supplier = null,
    string? SubUnit = null,
    decimal? SubFactor = null,
    decimal? RemainingQty = null,
    decimal? OpenedShelfLifeDays = null,
    bool PostToFinance = true,
    string? Sku = null,
    string? Brand = null,
    string? Category = null,
    string? Storage = null,
    string? CatalogNote = null,
    decimal? MinStock = null);

public sealed class IngredientConversionInput
{
    public string? FromUnit { get; set; }
    public string? ToUnit { get; set; }
    public decimal Factor { get; set; }
}
public sealed record SaveIngredientInfoRequest(int Id, string? Name, string? Unit, string? Sku, string? Brand, string? Category = null, string? Storage = null, string? Note = null, string? SubUnit = null, decimal? SubFactor = null, decimal MinStock = 0, IReadOnlyList<IngredientConversionInput>? ExtraConversions = null, bool ReplaceConversions = false, decimal OpenedShelfLifeDays = 0);

public sealed class GetInventoryHandler(IIngredientRepository repo)
{
    public async Task<Result<InventoryDto>> HandleAsync(string? from, string? to, CancellationToken ct = default)
    {
        var entriesTask = repo.GetIngredientsAsync(from, to, ct);
        var catalogTask = repo.GetIngredientCatalogAsync(ct);
        await Task.WhenAll(entriesTask, catalogTask).ConfigureAwait(false);
        return Result<InventoryDto>.Success(new InventoryDto(await entriesTask.ConfigureAwait(false), await catalogTask.ConfigureAwait(false)));
    }
}

public sealed class SaveIngredientHandler(IIngredientRepository repo, IIngredientCategoryRepository categoryRepo, IRecipeCostService costService, IFinanceRepository financeRepo, IBusinessClock clock)
{
    public async Task<Result<int>> HandleAsync(SaveIngredientRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.ItemName))
            return Result<int>.Failure(new Error("validation", "Tên nguyên liệu không được trống."));
        if (request.Quantity < 0 || request.UnitPrice < 0 || request.TotalPrice < 0)
            return Result<int>.Failure(new Error("validation", "Số lượng và giá không được âm."));
        if (request.OpenedShelfLifeDays is < 0)
            return Result<int>.Failure(new Error("validation", "Hạn sau khi mở không được âm."));
        var rawUnit = (request.Unit ?? string.Empty).Trim();
        var standardUnit = string.Empty;
        if (rawUnit.Length > 0 && !StandardMeasurement.TryStandardize(rawUnit, out standardUnit))
            return Result<int>.Failure(new Error("validation", "Đơn vị không hợp lệ."));
        string? subUnit = null;
        decimal? subFactor = null;
        if (StandardMeasurement.IsPackaging(standardUnit))
        {
            if (!StandardMeasurement.TryStandardize(request.SubUnit, out var parsedSub) || !StandardMeasurement.IsAllowedSubUnit(standardUnit, parsedSub))
                return Result<int>.Failure(new Error("validation", "Đơn vị đóng gói cần chỉ định đơn vị nhỏ hơn (ví dụ: gói → g, thùng → chai)."));
            if (request.SubFactor is null or <= 0)
                return Result<int>.Failure(new Error("validation", "Số lượng quy đổi phải lớn hơn 0."));
            subUnit = parsedSub;
            subFactor = request.SubFactor;
        }
        var total = request.TotalPrice;
        if (total <= 0 && request.Quantity > 0 && request.UnitPrice > 0) total = request.Quantity * request.UnitPrice;
        var sku = string.IsNullOrWhiteSpace(request.Sku) ? null : request.Sku.Trim().ToUpperInvariant();
        if (sku is { Length: > 60 }) return Result<int>.Failure(new Error("validation", "SKU quá dài (tối đa 60 ký tự)."));
        var brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim();
        if (brand is { Length: > 120 }) return Result<int>.Failure(new Error("validation", "Thương hiệu quá dài (tối đa 120 ký tự)."));
        var category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category.Trim();
        if (category is { Length: > 60 }) return Result<int>.Failure(new Error("validation", "Nhóm nguyên liệu quá dài (tối đa 60 ký tự)."));
        if (category is not null && !await categoryRepo.ExistsAsync(category, ct).ConfigureAwait(false))
            return Result<int>.Failure(new Error("validation", "Nhóm nguyên liệu không hợp lệ."));
        var storage = string.IsNullOrWhiteSpace(request.Storage) ? null : request.Storage.Trim();
        if (storage is { Length: > 60 }) return Result<int>.Failure(new Error("validation", "Nơi bảo quản quá dài (tối đa 60 ký tự)."));
        var catalogNote = string.IsNullOrWhiteSpace(request.CatalogNote) ? null : request.CatalogNote.Trim();
        if (catalogNote is { Length: > 300 }) return Result<int>.Failure(new Error("validation", "Ghi chú nguyên liệu quá dài (tối đa 300 ký tự)."));
        if (request.MinStock is < 0m) return Result<int>.Failure(new Error("validation", "Ngưỡng tồn tối thiểu không được âm."));
        var entry = new IngredientEntry
        {
            Id = request.Id ?? 0,
            ItemName = request.ItemName.Trim(),
            Unit = standardUnit,
            Quantity = request.Quantity,
            RemainingQty = request.RemainingQty,
            OpenedShelfLifeDays = request.OpenedShelfLifeDays ?? 0m,
            UnitPrice = request.UnitPrice,
            TotalPrice = total,
            PurchaseDate = string.IsNullOrWhiteSpace(request.PurchaseDate) ? null : request.PurchaseDate.Trim(),
            ExpiryDate = string.IsNullOrWhiteSpace(request.ExpiryDate) ? null : request.ExpiryDate.Trim(),
            ProductionDate = string.IsNullOrWhiteSpace(request.ProductionDate) ? null : request.ProductionDate.Trim(),
            OpenedDate = string.IsNullOrWhiteSpace(request.OpenedDate) ? null : request.OpenedDate.Trim(),
            UsedDate = string.IsNullOrWhiteSpace(request.UsedDate) ? null : request.UsedDate.Trim(),
            FinishedDate = string.IsNullOrWhiteSpace(request.FinishedDate) ? null : request.FinishedDate.Trim(),
            UseReason = string.IsNullOrWhiteSpace(request.UseReason) ? null : request.UseReason.Trim(),
            Supplier = string.IsNullOrWhiteSpace(request.Supplier) ? null : request.Supplier.Trim(),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            Brand = brand
        };
        try
        {
            var catalog = await repo.GetIngredientCatalogAsync(ct).ConfigureAwait(false);
            var requestedName = request.ItemName.Trim();
            IngredientCatalogItem? target = null;
            if (entry.Id > 0)
            {
                var existingRows = await repo.GetIngredientsAsync(null, null, ct).ConfigureAwait(false);
                var existing = existingRows.FirstOrDefault(e => e.Id == entry.Id);
                if (existing?.IngredientId is int catalogId)
                    target = catalog.FirstOrDefault(c => c.Id == catalogId);
            }
            target ??= catalog.FirstOrDefault(c => string.Equals(c.Name, requestedName, StringComparison.OrdinalIgnoreCase));
            if (target is not null &&
                !string.Equals(target.Name, requestedName, StringComparison.OrdinalIgnoreCase) &&
                catalog.Any(c => c.Id != target.Id && string.Equals(c.Name, requestedName, StringComparison.OrdinalIgnoreCase)))
                return Result<int>.Failure(new Error("conflict", "Tên hoặc SKU đã được dùng cho nguyên liệu khác."));
            if (sku is not null && catalog.Any(c => c.Id != target?.Id && string.Equals(c.Sku, sku, StringComparison.OrdinalIgnoreCase)))
                return Result<int>.Failure(new Error("conflict", "Tên hoặc SKU đã được dùng cho nguyên liệu khác."));
            if (target is not null)
            {
                entry.IngredientId = target.Id;
                await repo.UpdateIngredientMasterAsync(target.Id, requestedName, standardUnit, sku, brand, category, storage, catalogNote, request.MinStock, request.OpenedShelfLifeDays, ct).ConfigureAwait(false);
            }
            if (entry.Id == 0)
            {
                await repo.AddIngredientAsync(entry, ct).ConfigureAwait(false);
            }
            else if (!await repo.UpdateIngredientAsync(entry, ct).ConfigureAwait(false))
            {
                return Result<int>.Failure(new Error("not_found", "Không tìm thấy nguyên liệu."));
            }
            if (entry.IngredientId.HasValue && target is null)
                await repo.UpdateIngredientMasterAsync(entry.IngredientId.Value, requestedName, standardUnit, sku, brand, category, storage, catalogNote, request.MinStock, request.OpenedShelfLifeDays, ct).ConfigureAwait(false);
            if (subUnit is not null && subFactor is not null && entry.IngredientId.HasValue)
                await repo.UpsertIngredientConversionAsync(entry.IngredientId.Value, standardUnit, subUnit, subFactor.Value, ct).ConfigureAwait(false);
            await SyncFinanceAsync(entry, request.PostToFinance, ct).ConfigureAwait(false);
            await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
            return Result<int>.Success(entry.Id);
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
        {
            return Result<int>.Failure(new Error("conflict", "Tên hoặc SKU đã được dùng cho nguyên liệu khác."));
        }
    }
    private async Task SyncFinanceAsync(IngredientEntry entry, bool postToFinance, CancellationToken ct)
    {
        var linked = await financeRepo.GetFinanceByIngredientEntryIdAsync(entry.Id, ct).ConfigureAwait(false);
        if (!postToFinance || entry.TotalPrice <= 0m)
        {
            if (linked is not null) await financeRepo.DeleteFinanceAsync(linked.Id, ct).ConfigureAwait(false);
            return;
        }
        var date = !string.IsNullOrWhiteSpace(entry.PurchaseDate)
            ? entry.PurchaseDate.Trim()
            : clock.BusinessToday().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var description = $"Nhập nguyên liệu: {entry.ItemName} ({entry.Quantity.ToString("0.##", CultureInfo.InvariantCulture)} {entry.Unit})";
        var noteParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(entry.Supplier)) noteParts.Add("NCC: " + entry.Supplier);
        if (!string.IsNullOrWhiteSpace(entry.Note)) noteParts.Add(entry.Note);
        var note = noteParts.Count > 0 ? string.Join(" • ", noteParts) : null;
        if (linked is null)
        {
            await financeRepo.AddFinanceAsync(new FinanceEntry
            {
                EntryDate = date,
                Description = description,
                Income = 0m,
                Expense = entry.TotalPrice,
                Note = note,
                EntryKind = "normal",
                ExpenseKind = "ingredient",
                IngredientEntryId = entry.Id
            }, ct).ConfigureAwait(false);
            return;
        }
        linked.EntryDate = date;
        linked.Description = description;
        linked.Income = 0m;
        linked.Expense = entry.TotalPrice;
        linked.Note = note;
        linked.EntryKind = "normal";
        linked.ExpenseKind = "ingredient";
        linked.IngredientEntryId = entry.Id;
        await financeRepo.UpdateFinanceAsync(linked, ct).ConfigureAwait(false);
    }
}

public sealed class OpenIngredientHandler(IIngredientRepository repo, IRecipeCostService costService)
{
    public async Task<Result<int>> HandleAsync(int id, decimal openQty, string? openedDate, decimal? shelfLifeDays, CancellationToken ct = default)
    {
        if (id <= 0) return Result<int>.Failure(new Error("not_found", "Không tìm thấy lần nhập."));
        if (openQty <= 0m) return Result<int>.Failure(new Error("validation", "Số lượng mở phải lớn hơn 0."));
        if (shelfLifeDays is < 0m) return Result<int>.Failure(new Error("validation", "Hạn sau khi mở không được âm."));
        var dateText = string.IsNullOrWhiteSpace(openedDate) ? string.Empty : openedDate.Trim();
        if (!DateTime.TryParseExact(dateText, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
            return Result<int>.Failure(new Error("validation", "Ngày mở không hợp lệ."));
        var days = shelfLifeDays ?? 0m;
        var entries = await repo.GetIngredientsAsync(null, null, ct).ConfigureAwait(false);
        var row = entries.FirstOrDefault(e => e.Id == id);
        if (row is null) return Result<int>.Failure(new Error("not_found", "Không tìm thấy lần nhập."));
        if (!string.IsNullOrWhiteSpace(row.OpenedDate))
            return Result<int>.Failure(new Error("validation", "Bao bì này đã được mở trước đó."));
        var available = row.RemainingQty ?? row.Quantity;
        if (openQty > available)
            return Result<int>.Failure(new Error("validation", $"Số lượng mở vượt quá số còn lại ({available:0.##} {row.Unit})."));
        var newId = await repo.OpenIngredientAsync(id, openQty, dateText, days, null, ct).ConfigureAwait(false);
        if (newId is null) return Result<int>.Failure(new Error("validation", "Không thể tách bao bì đã mở."));
        await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
        return Result<int>.Success(newId.Value);
    }
}
public sealed class FinishIngredientHandler(IIngredientRepository repo, IBusinessClock clock)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        if (id <= 0) return Result.Failure(new Error("not_found", "Không tìm thấy lần nhập."));
        var today = clock.BusinessToday().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var updated = await repo.FinishIngredientAsync(id, today, ct).ConfigureAwait(false);
        return updated ? Result.Success() : Result.Failure(new Error("not_found", "Không tìm thấy lần nhập."));
    }
}

public sealed class DeleteIngredientHandler(IIngredientRepository repo, IRecipeCostService costService, IFinanceRepository financeRepo)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        var linked = await financeRepo.GetFinanceByIngredientEntryIdAsync(id, ct).ConfigureAwait(false);
        await repo.DeleteIngredientAsync(id, ct).ConfigureAwait(false);
        if (linked is not null) await financeRepo.DeleteFinanceAsync(linked.Id, ct).ConfigureAwait(false);
        await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }
}

public sealed class DeleteCatalogIngredientHandler(IIngredientRepository repo, IFinanceRepository financeRepo, IRecipeCostService costService)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        if (id <= 0) return Result.Failure(new Error("not_found", "Không tìm thấy nguyên liệu."));
        var entries = await repo.GetIngredientsAsync(null, null, ct).ConfigureAwait(false);
        foreach (var batchId in entries.Where(e => e.IngredientId == id).Select(e => e.Id))
        {
            var linked = await financeRepo.GetFinanceByIngredientEntryIdAsync(batchId, ct).ConfigureAwait(false);
            if (linked is not null) await financeRepo.DeleteFinanceAsync(linked.Id, ct).ConfigureAwait(false);
        }
        var deleted = await repo.DeleteCatalogIngredientAsync(id, ct).ConfigureAwait(false);
        if (!deleted) return Result.Failure(new Error("not_found", "Không tìm thấy nguyên liệu."));
        await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }
}

public sealed class SaveIngredientInfoHandler(IIngredientRepository repo, IIngredientCategoryRepository categoryRepo, IRecipeCostService costService)
{
    public async Task<Result> HandleAsync(SaveIngredientInfoRequest request, CancellationToken ct = default)
    {
        if (request.Id <= 0) return Result.Failure(new Error("not_found", "Không tìm thấy nguyên liệu."));
        if (string.IsNullOrWhiteSpace(request.Name))
            return Result.Failure(new Error("validation", "Tên nguyên liệu không được trống."));
        var name = request.Name.Trim();
        var rawUnit = (request.Unit ?? string.Empty).Trim();
        var unit = string.Empty;
        if (rawUnit.Length > 0 && !StandardMeasurement.TryStandardize(rawUnit, out unit))
            return Result.Failure(new Error("validation", "Đơn vị không hợp lệ."));
        string? subUnit = null;
        decimal? subFactor = null;
        if (StandardMeasurement.IsPackaging(unit))
        {
            if (!StandardMeasurement.TryStandardize(request.SubUnit, out var parsedSub) || !StandardMeasurement.IsAllowedSubUnit(unit, parsedSub))
                return Result.Failure(new Error("validation", "Đơn vị đóng gói cần chỉ định đơn vị nhỏ hơn (ví dụ: gói → g, thùng → chai)."));
            if (request.SubFactor is null or <= 0)
                return Result.Failure(new Error("validation", "Số lượng quy đổi phải lớn hơn 0."));
            subUnit = parsedSub;
            subFactor = request.SubFactor;
        }
        var sku = string.IsNullOrWhiteSpace(request.Sku) ? null : request.Sku.Trim().ToUpperInvariant();
        if (sku is { Length: > 60 }) return Result.Failure(new Error("validation", "SKU quá dài (tối đa 60 ký tự)."));
        var brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim();
        if (brand is { Length: > 120 }) return Result.Failure(new Error("validation", "Thương hiệu quá dài (tối đa 120 ký tự)."));
        var category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category.Trim();
        if (category is { Length: > 60 }) return Result.Failure(new Error("validation", "Nhóm nguyên liệu quá dài (tối đa 60 ký tự)."));
        if (category is not null && !await categoryRepo.ExistsAsync(category, ct).ConfigureAwait(false))
            return Result.Failure(new Error("validation", "Nhóm nguyên liệu không hợp lệ."));
        var storage = string.IsNullOrWhiteSpace(request.Storage) ? null : request.Storage.Trim();
        if (storage is { Length: > 60 }) return Result.Failure(new Error("validation", "Nơi bảo quản quá dài (tối đa 60 ký tự)."));
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note is { Length: > 300 }) return Result.Failure(new Error("validation", "Ghi chú quá dài (tối đa 300 ký tự)."));
        if (request.OpenedShelfLifeDays < 0m) return Result.Failure(new Error("validation", "Hạn sau khi mở không được âm."));
        var conversions = new List<IngredientConversion>();
        if (request.ReplaceConversions)
        {
            if (subUnit is not null && subFactor is not null)
                conversions.Add(new IngredientConversion { IngredientId = request.Id, FromUnit = unit, ToUnit = subUnit, Factor = subFactor.Value });
            foreach (var extra in request.ExtraConversions ?? Array.Empty<IngredientConversionInput>())
            {
                if (!StandardMeasurement.TryStandardize(extra.FromUnit, out var from) || !StandardMeasurement.TryStandardize(extra.ToUnit, out var to))
                    return Result.Failure(new Error("validation", "Đơn vị quy đổi không hợp lệ."));
                if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
                    return Result.Failure(new Error("validation", "Đơn vị quy đổi phải khác đơn vị gốc."));
                if (extra.Factor <= 0m)
                    return Result.Failure(new Error("validation", "Hệ số quy đổi phải lớn hơn 0."));
                if (conversions.Any(c => string.Equals(c.FromUnit, from, StringComparison.OrdinalIgnoreCase) && string.Equals(c.ToUnit, to, StringComparison.OrdinalIgnoreCase)))
                    continue;
                conversions.Add(new IngredientConversion { IngredientId = request.Id, FromUnit = from, ToUnit = to, Factor = extra.Factor });
            }
        }
        try
        {
            var ok = await repo.UpdateIngredientInfoAsync(request.Id, name, unit, sku, brand, category, storage, note, request.MinStock, request.OpenedShelfLifeDays, ct).ConfigureAwait(false);
            if (!ok) return Result.Failure(new Error("not_found", "Không tìm thấy nguyên liệu."));
            if (request.ReplaceConversions)
                await repo.ReplaceIngredientConversionsAsync(request.Id, conversions, ct).ConfigureAwait(false);
            else if (subUnit is not null && subFactor is not null)
                await repo.UpsertIngredientConversionAsync(request.Id, unit, subUnit, subFactor.Value, ct).ConfigureAwait(false);
            await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
            return Result.Success();
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(new Error("conflict", "Tên hoặc SKU đã được dùng cho nguyên liệu khác."));
        }
    }
}
