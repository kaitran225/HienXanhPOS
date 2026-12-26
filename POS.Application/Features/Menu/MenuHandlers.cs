using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Application.Features.Menu;

public sealed record MenuCatalogDto(
    IReadOnlyList<MenuItem> Products,
    IReadOnlyList<Category> Categories,
    IReadOnlyList<Discount> Discounts,
    IReadOnlyDictionary<int, int>? StockEstimates = null);

public sealed class GetMenuCatalogHandler(
    IMenuItemRepository items,
    ICategoryRepository categories,
    IDiscountRepository discounts,
    IRecipeCostService costService,
    IMenuStockEstimator stockEstimator)
{
    public async Task<Result<MenuCatalogDto>> HandleAsync(CancellationToken ct = default)
    {
        var products = (await items.GetAllAsync(ct).ConfigureAwait(false)).ToList();
        var cats = await categories.GetAllAsync(ct).ConfigureAwait(false);
        var disc = await discounts.GetAllAsync(ct).ConfigureAwait(false);
        var recipeCosts = await costService.GetRecipeCostsAsync(ct).ConfigureAwait(false);
        var costByMenu = recipeCosts.Where(r => r.MenuItemId.HasValue).GroupBy(r => r.MenuItemId!.Value)
            .ToDictionary(g => g.Key, g => g.First().TotalCost);
        foreach (var product in products)
        {
            if (product.CostOverride.HasValue) product.CostPrice = product.CostOverride;
            else if (costByMenu.TryGetValue(product.Id, out var derived)) product.CostPrice = derived;
            else product.CostPrice = null;
        }
        var estimates = await stockEstimator.EstimateAsync(ct).ConfigureAwait(false);
        return Result<MenuCatalogDto>.Success(new MenuCatalogDto(products, cats, disc, estimates));
    }
}

public sealed record SaveProductRequest(
    int? Id, string? Name, decimal SellPrice, int CategoryId,
    decimal? CostOverride, string? ImagePath,
    string? Description = null, string? EnglishName = null, string? Code = null, string? Barcode = null,
    bool IsFeatured = false, bool IsAvailable = true, string? ActorUsername = null);

public sealed class SaveProductHandler(
    IMenuItemRepository repo,
    ICategoryRepository categories,
    IRecipeCostService costService,
    IPriceChangePolicy pricePolicy,
    IPriceHistoryRepository priceHistory,
    IBusinessClock clock)
{
    public async Task<Result<int>> HandleAsync(SaveProductRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return Result<int>.Failure(new Error("validation", "Tên sản phẩm không được trống."));
        if (request.SellPrice < 0) return Result<int>.Failure(new Error("validation", "Giá bán không hợp lệ."));
        if (request.CostOverride is < 0) return Result<int>.Failure(new Error("validation", "Giá vốn tuỳ chỉnh không hợp lệ."));
        if (request.CategoryId <= 0) return Result<int>.Failure(new Error("validation", "Vui lòng chọn danh mục."));
        if (request.Description is { Length: > 500 }) return Result<int>.Failure(new Error("validation", "Mô tả quá dài (tối đa 500 ký tự)."));
        if (request.Code is { Length: > 40 }) return Result<int>.Failure(new Error("validation", "Mã món quá dài (tối đa 40 ký tự)."));
        if (request.Barcode is { Length: > 60 }) return Result<int>.Failure(new Error("validation", "Barcode quá dài (tối đa 60 ký tự)."));
        if (await categories.GetByIdAsync(request.CategoryId, ct).ConfigureAwait(false) is null)
            return Result<int>.Failure(new Error("not_found", "Không tìm thấy danh mục."));

        var existing = request.Id.HasValue ? await repo.GetByIdAsync(request.Id.Value, ct).ConfigureAwait(false) : null;
        if (request.Id.HasValue && existing is null)
            return Result<int>.Failure(new Error("not_found", "Không tìm thấy sản phẩm."));
        var sellPriceChanged = existing is null || existing.SellPrice != request.SellPrice;
        var costOverrideChanged = existing is null ? request.CostOverride.HasValue : existing.CostOverride != request.CostOverride;
        if (existing is not null && (sellPriceChanged || costOverrideChanged) && !pricePolicy.CanChangePrice(out var blocked))
            return Result<int>.Failure(new Error("price_change_blocked", blocked));
        var item = new MenuItem
        {
            Id = request.Id ?? 0,
            Name = request.Name.Trim(),
            SellPrice = request.SellPrice,
            CategoryId = request.CategoryId,
            CostOverride = request.CostOverride,
            CostPrice = existing?.CostPrice,
            Image = existing?.Image,
            ImagePath = string.IsNullOrWhiteSpace(request.ImagePath) ? null : request.ImagePath.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            EnglishName = string.IsNullOrWhiteSpace(request.EnglishName) ? null : request.EnglishName.Trim(),
            Code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim().ToUpperInvariant(),
            Barcode = string.IsNullOrWhiteSpace(request.Barcode) ? null : request.Barcode.Trim(),
            IsFeatured = request.IsFeatured,
            IsAvailable = request.IsAvailable
        };
        try
        {
            if (item.Id == 0) await repo.AddAsync(item, ct).ConfigureAwait(false);
            else await repo.UpdateAsync(item, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
        {
            return Result<int>.Failure(new Error("conflict", "Mã món đã được dùng cho sản phẩm khác."));
        }
        await RecordPriceHistoryAsync(request, existing, item, ct).ConfigureAwait(false);
        await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
        return Result<int>.Success(item.Id);
    }

    private async Task RecordPriceHistoryAsync(SaveProductRequest request, MenuItem? existing, MenuItem item, CancellationToken ct)
    {
        var actor = string.IsNullOrWhiteSpace(request.ActorUsername) ? "Staff" : request.ActorUsername.Trim();
        var changedAt = clock.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        var entries = new List<PriceHistoryEntry>();
        if (existing is null)
        {
            entries.Add(new PriceHistoryEntry { EntityType = "menu_item", EntityId = item.Id, EntityName = item.Name, Field = "sell_price", OldValue = null, NewValue = item.SellPrice, ChangedBy = actor, ChangedAt = changedAt, Reason = "Khởi tạo" });
            if (item.CostOverride.HasValue)
                entries.Add(new PriceHistoryEntry { EntityType = "menu_item", EntityId = item.Id, EntityName = item.Name, Field = "cost_override", OldValue = null, NewValue = item.CostOverride, ChangedBy = actor, ChangedAt = changedAt, Reason = "Khởi tạo" });
        }
        else
        {
            if (existing.SellPrice != item.SellPrice)
                entries.Add(new PriceHistoryEntry { EntityType = "menu_item", EntityId = item.Id, EntityName = item.Name, Field = "sell_price", OldValue = existing.SellPrice, NewValue = item.SellPrice, ChangedBy = actor, ChangedAt = changedAt, Reason = "Đổi giá" });
            if (existing.CostOverride != item.CostOverride)
                entries.Add(new PriceHistoryEntry { EntityType = "menu_item", EntityId = item.Id, EntityName = item.Name, Field = "cost_override", OldValue = existing.CostOverride, NewValue = item.CostOverride, ChangedBy = actor, ChangedAt = changedAt, Reason = "Đổi giá vốn" });
        }
        foreach (var entry in entries) await priceHistory.AddAsync(entry, ct).ConfigureAwait(false);
    }
}

public sealed class DeleteProductHandler(IMenuItemRepository repo)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        if (await repo.GetByIdAsync(id, ct).ConfigureAwait(false) is null)
            return Result.Failure(new Error("not_found", "Không tìm thấy sản phẩm."));
        await repo.DeleteAsync(id, ct).ConfigureAwait(false);
        return Result.Success();
    }
}

public sealed record SaveCategoryRequest(int? Id, string? Name);
public sealed class SaveCategoryHandler(ICategoryRepository repo)
{
    public async Task<Result<int>> HandleAsync(SaveCategoryRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return Result<int>.Failure(new Error("validation", "Tên danh mục không được trống."));
        var name = request.Name.Trim();
        if (request.Id.HasValue && await repo.GetByIdAsync(request.Id.Value, ct).ConfigureAwait(false) is null)
            return Result<int>.Failure(new Error("not_found", "Không tìm thấy danh mục."));
        var category = new Category { Id = request.Id ?? 0, Name = name };
        try
        {
            if (category.Id == 0) await repo.AddAsync(category, ct).ConfigureAwait(false);
            else await repo.UpdateAsync(category, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
        {
            return Result<int>.Failure(new Error("conflict", "Danh mục đã tồn tại."));
        }
        return Result<int>.Success(category.Id);
    }
}

public sealed class DeleteCategoryHandler(ICategoryRepository repo)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        if (await repo.GetByIdAsync(id, ct).ConfigureAwait(false) is null)
            return Result.Failure(new Error("not_found", "Không tìm thấy danh mục."));
        try { await repo.DeleteAsync(id, ct).ConfigureAwait(false); }
        catch (Exception ex) when (ex.Message.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase) || ex.Message.Contains("CONSTRAINT", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(new Error("conflict", "Danh mục đang được sử dụng."));
        }
        return Result.Success();
    }
}

public sealed record SaveDiscountRequest(
    int? Id, string? Name, string? Description, decimal Percentage, bool IsDisabled,
    DateTime? StartDate, DateTime? EndDate);

public sealed class SaveDiscountHandler(IDiscountRepository repo, IBusinessClock clock)
{
    public async Task<Result<int>> HandleAsync(SaveDiscountRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return Result<int>.Failure(new Error("validation", "Tên giảm giá không được trống."));
        if (request.Percentage <= 0 || request.Percentage > 100)
            return Result<int>.Failure(new Error("validation", "Phần trăm giảm phải trong khoảng 1-100."));
        var today = clock.BusinessToday().ToDateTime(TimeOnly.MinValue);
        var start = request.StartDate ?? today;
        var end = request.EndDate ?? start.AddMonths(1);
        if (end < start) return Result<int>.Failure(new Error("validation", "Ngày kết thúc phải sau ngày bắt đầu."));
        if (request.Id.HasValue && await repo.GetByIdAsync(request.Id.Value, ct).ConfigureAwait(false) is null)
            return Result<int>.Failure(new Error("not_found", "Không tìm thấy giảm giá."));
        var discount = new Discount
        {
            Id = request.Id ?? 0,
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Percentage = request.Percentage,
            IsDisabled = request.IsDisabled,
            StartDate = start,
            EndDate = end
        };
        if (discount.Id == 0) await repo.AddAsync(discount, ct).ConfigureAwait(false);
        else await repo.UpdateAsync(discount, ct).ConfigureAwait(false);
        return Result<int>.Success(discount.Id);
    }
}

public sealed class DeleteDiscountHandler(IDiscountRepository repo)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        if (await repo.GetByIdAsync(id, ct).ConfigureAwait(false) is null)
            return Result.Failure(new Error("not_found", "Không tìm thấy giảm giá."));
        await repo.DeleteAsync(id, ct).ConfigureAwait(false);
        return Result.Success();
    }
}
