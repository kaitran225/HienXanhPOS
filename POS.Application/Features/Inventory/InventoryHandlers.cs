using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Application.Features.Inventory;

public sealed record InventoryDto(
    IReadOnlyList<IngredientEntry> Ingredients,
    IReadOnlyList<IngredientCatalogItem> Catalog,
    IReadOnlyList<UnitConversion> UnitConversions);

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
    string? Supplier = null);

public sealed record ConversionInput(string? FromUnit, string? ToUnit, decimal Factor);
public sealed record SaveIngredientInfoRequest(int Id, string? Name, string? Unit, string? Sku, string? Brand);

public sealed class GetInventoryHandler(IIngredientRepository repo)
{
    public async Task<Result<InventoryDto>> HandleAsync(string? from, string? to, CancellationToken ct = default)
    {
        var entries = await repo.GetIngredientsAsync(from, to, ct).ConfigureAwait(false);
        var catalog = await repo.GetIngredientCatalogAsync(ct).ConfigureAwait(false);
        var conversions = await repo.GetUnitConversionsAsync(ct).ConfigureAwait(false);
        return Result<InventoryDto>.Success(new InventoryDto(entries, catalog, conversions));
    }
}

public sealed class SaveIngredientHandler(IIngredientRepository repo, IRecipeCostService costService)
{
    public async Task<Result<int>> HandleAsync(SaveIngredientRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.ItemName))
            return Result<int>.Failure(new Error("validation", "Tên nguyên liệu không được trống."));
        if (request.Quantity < 0 || request.UnitPrice < 0 || request.TotalPrice < 0)
            return Result<int>.Failure(new Error("validation", "Số lượng và giá không được âm."));
        var total = request.TotalPrice;
        if (total <= 0 && request.Quantity > 0 && request.UnitPrice > 0) total = request.Quantity * request.UnitPrice;
        var entry = new IngredientEntry
        {
            Id = request.Id ?? 0,
            ItemName = request.ItemName.Trim(),
            Unit = (request.Unit ?? string.Empty).Trim(),
            Quantity = request.Quantity,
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
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()
        };
        if (entry.Id == 0)
        {
            await repo.AddIngredientAsync(entry, ct).ConfigureAwait(false);
        }
        else if (!await repo.UpdateIngredientAsync(entry, ct).ConfigureAwait(false))
        {
            return Result<int>.Failure(new Error("not_found", "Không tìm thấy nguyên liệu."));
        }
        await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
        return Result<int>.Success(entry.Id);
    }
}

public sealed class DeleteIngredientHandler(IIngredientRepository repo, IRecipeCostService costService)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        await repo.DeleteIngredientAsync(id, ct).ConfigureAwait(false);
        await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }
}

public sealed class SaveIngredientInfoHandler(IIngredientRepository repo)
{
    public async Task<Result> HandleAsync(SaveIngredientInfoRequest request, CancellationToken ct = default)
    {
        if (request.Id <= 0) return Result.Failure(new Error("not_found", "Không tìm thấy nguyên liệu."));
        if (string.IsNullOrWhiteSpace(request.Name))
            return Result.Failure(new Error("validation", "Tên nguyên liệu không được trống."));
        var name = request.Name.Trim();
        var unit = (request.Unit ?? string.Empty).Trim();
        var sku = string.IsNullOrWhiteSpace(request.Sku) ? null : request.Sku.Trim().ToUpperInvariant();
        if (sku is { Length: > 60 }) return Result.Failure(new Error("validation", "SKU quá dài (tối đa 60 ký tự)."));
        var brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim();
        if (brand is { Length: > 120 }) return Result.Failure(new Error("validation", "Thương hiệu quá dài (tối đa 120 ký tự)."));
        try
        {
            var ok = await repo.UpdateIngredientInfoAsync(request.Id, name, unit, sku, brand, ct).ConfigureAwait(false);
            return ok ? Result.Success() : Result.Failure(new Error("not_found", "Không tìm thấy nguyên liệu."));
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(new Error("conflict", "Tên hoặc SKU đã được dùng cho nguyên liệu khác."));
        }
    }
}
public sealed class SaveConversionsHandler(IIngredientRepository repo, IRecipeCostService costService)
{
    public async Task<Result> HandleAsync(int ingredientId, IReadOnlyList<ConversionInput>? inputs, CancellationToken ct = default)
    {
        var conversions = new List<IngredientConversion>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var input in inputs ?? Array.Empty<ConversionInput>())
        {
            var from = (input.FromUnit ?? string.Empty).Trim();
            var to = (input.ToUnit ?? string.Empty).Trim();
            if (from.Length == 0 || to.Length == 0)
                return Result.Failure(new Error("validation", "Đơn vị không được trống."));
            if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
                return Result.Failure(new Error("validation", "Hai đơn vị quy đổi phải khác nhau."));
            if (input.Factor <= 0)
                return Result.Failure(new Error("validation", "Hệ số quy đổi phải lớn hơn 0."));
            if (!seen.Add(from + "|" + to)) continue;
            conversions.Add(new IngredientConversion
            {
                IngredientId = ingredientId,
                FromUnit = from,
                ToUnit = to,
                Factor = input.Factor
            });
        }
        var ok = await repo.ReplaceIngredientConversionsAsync(ingredientId, conversions, ct).ConfigureAwait(false);
        if (!ok) return Result.Failure(new Error("not_found", "Không tìm thấy nguyên liệu."));
        await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }
}
