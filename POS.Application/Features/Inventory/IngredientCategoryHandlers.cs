using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
using POS.Core.Models;

namespace POS.Application.Features.Inventory;

public sealed class GetIngredientCategoriesHandler(IIngredientCategoryRepository repo)
{
    public async Task<Result<IReadOnlyList<IngredientCategory>>> HandleAsync(CancellationToken ct = default)
    {
        var list = await repo.GetAllAsync(ct).ConfigureAwait(false);
        return Result<IReadOnlyList<IngredientCategory>>.Success(list);
    }
}

public sealed record SaveIngredientCategoryRequest(int? Id, string? Name);

public sealed class SaveIngredientCategoryHandler(IIngredientCategoryRepository repo)
{
    public async Task<Result<int>> HandleAsync(SaveIngredientCategoryRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<int>.Failure(new Error("validation", "Tên nhóm nguyên liệu không được trống."));
        var name = request.Name.Trim();
        if (name.Length > 60)
            return Result<int>.Failure(new Error("validation", "Tên nhóm nguyên liệu quá dài (tối đa 60 ký tự)."));
        if (request.Id.HasValue && await repo.GetByIdAsync(request.Id.Value, ct).ConfigureAwait(false) is null)
            return Result<int>.Failure(new Error("not_found", "Không tìm thấy nhóm nguyên liệu."));
        var category = new IngredientCategory { Id = request.Id ?? 0, Name = name };
        try
        {
            if (category.Id == 0) await repo.AddAsync(category, ct).ConfigureAwait(false);
            else if (!await repo.UpdateAsync(category, ct).ConfigureAwait(false))
                return Result<int>.Failure(new Error("not_found", "Không tìm thấy nhóm nguyên liệu."));
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
        {
            return Result<int>.Failure(new Error("conflict", "Nhóm nguyên liệu đã tồn tại."));
        }
        return Result<int>.Success(category.Id);
    }
}

public sealed class DeleteIngredientCategoryHandler(IIngredientCategoryRepository repo)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        var category = await repo.GetByIdAsync(id, ct).ConfigureAwait(false);
        if (category is null) return Result.Failure(new Error("not_found", "Không tìm thấy nhóm nguyên liệu."));
        var all = await repo.GetAllAsync(ct).ConfigureAwait(false);
        var used = all.FirstOrDefault(c => c.Id == id)?.IngredientCount ?? 0;
        if (used > 0)
            return Result.Failure(new Error("conflict", $"Nhóm nguyên liệu đang được sử dụng bởi {used} nguyên liệu."));
        await repo.DeleteAsync(id, ct).ConfigureAwait(false);
        return Result.Success();
    }
}
