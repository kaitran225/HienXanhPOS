using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Application.Features.Menu;

public sealed record MenuCatalogDto(
    IReadOnlyList<MenuItem> Products,
    IReadOnlyList<Category> Categories,
    IReadOnlyList<Discount> Discounts);

public sealed class GetMenuCatalogHandler(
    IMenuItemRepository items,
    ICategoryRepository categories,
    IDiscountRepository discounts,
    IRecipeCostService costService)
{
    public async Task<Result<MenuCatalogDto>> HandleAsync(CancellationToken ct = default)
    {
        var products = (await items.GetAllAsync(ct).ConfigureAwait(false)).ToList();
        var cats = await categories.GetAllAsync(ct).ConfigureAwait(false);
        var disc = await discounts.GetAllAsync(ct).ConfigureAwait(false);
        var recipeCosts = await costService.GetRecipeCostsAsync(ct).ConfigureAwait(false);
        var costByMenu = recipeCosts.Where(r => r.MenuItemId.HasValue).GroupBy(r => r.MenuItemId!.Value)
            .ToDictionary(g => g.Key, g => g.First().TotalCost ?? g.First().KnownCost);
        foreach (var product in products)
        {
            if (product.CostOverride.HasValue) product.CostPrice = product.CostOverride;
            else if (costByMenu.TryGetValue(product.Id, out var derived)) product.CostPrice = derived;
        }
        return Result<MenuCatalogDto>.Success(new MenuCatalogDto(products, cats, disc));
    }
}

public sealed record SaveProductRequest(
    int? Id, string? Name, decimal SellPrice, int CategoryId, int Quantity, int ReorderLevel,
    decimal? CostOverride, string? ImagePath);

public sealed class SaveProductHandler(IMenuItemRepository repo, ICategoryRepository categories, IRecipeCostService costService)
{
    public async Task<Result<int>> HandleAsync(SaveProductRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return Result<int>.Failure(new Error("validation", "Tên sản phẩm không được trống."));
        if (request.SellPrice < 0) return Result<int>.Failure(new Error("validation", "Giá bán không hợp lệ."));
        if (request.CostOverride is < 0) return Result<int>.Failure(new Error("validation", "Giá vốn tuỳ chỉnh không hợp lệ."));
        if (request.Quantity < 0) return Result<int>.Failure(new Error("validation", "Tồn kho không hợp lệ."));
        if (request.CategoryId <= 0) return Result<int>.Failure(new Error("validation", "Vui lòng chọn danh mục."));
        if (await categories.GetByIdAsync(request.CategoryId, ct).ConfigureAwait(false) is null)
            return Result<int>.Failure(new Error("not_found", "Không tìm thấy danh mục."));

        var existing = request.Id.HasValue ? await repo.GetByIdAsync(request.Id.Value, ct).ConfigureAwait(false) : null;
        if (request.Id.HasValue && existing is null)
            return Result<int>.Failure(new Error("not_found", "Không tìm thấy sản phẩm."));
        var item = new MenuItem
        {
            Id = request.Id ?? 0,
            Name = request.Name.Trim(),
            SellPrice = request.SellPrice,
            CategoryId = request.CategoryId,
            Quantity = request.Quantity,
            ReorderLevel = Math.Max(0, request.ReorderLevel),
            CostOverride = request.CostOverride,
            CostPrice = existing?.CostPrice,
            Image = existing?.Image,
            ImagePath = string.IsNullOrWhiteSpace(request.ImagePath) ? null : request.ImagePath.Trim()
        };
        if (item.Id == 0) await repo.AddAsync(item, ct).ConfigureAwait(false);
        else await repo.UpdateAsync(item, ct).ConfigureAwait(false);
        await costService.RefreshMenuCostsAsync(ct).ConfigureAwait(false);
        return Result<int>.Success(item.Id);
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
