using POS.Core.Models;

namespace POS.Application.Abstractions.Persistence;

public interface IFinanceRepository
{
    Task<IReadOnlyList<FinanceEntry>> GetFinanceAsync(string? from, string? to, CancellationToken cancellationToken = default);
    Task<FinanceEntry?> GetFinanceByIngredientEntryIdAsync(int ingredientEntryId, CancellationToken cancellationToken = default);
    Task<FinanceEntry> AddFinanceAsync(FinanceEntry entry, CancellationToken cancellationToken = default);
    Task<bool> UpdateFinanceAsync(FinanceEntry entry, CancellationToken cancellationToken = default);
    Task DeleteFinanceAsync(int id, CancellationToken cancellationToken = default);
}

public interface ISalesLogRepository
{
    Task<IReadOnlyList<DailySaleEntry>> GetDailySalesAsync(string? from, string? to, CancellationToken cancellationToken = default);
    Task<DailySaleEntry> AddDailySaleAsync(DailySaleEntry entry, CancellationToken cancellationToken = default);
    Task<bool> UpdateDailySaleAsync(DailySaleEntry entry, CancellationToken cancellationToken = default);
    Task DeleteDailySaleAsync(int id, CancellationToken cancellationToken = default);
}

public interface IIngredientRepository
{
    Task<IReadOnlyList<IngredientEntry>> GetIngredientsAsync(string? from, string? to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IngredientCatalogItem>> GetIngredientCatalogAsync(CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
    Task<IngredientEntry> AddIngredientAsync(IngredientEntry entry, CancellationToken cancellationToken = default);
    Task<bool> UpdateIngredientAsync(IngredientEntry entry, CancellationToken cancellationToken = default);
    Task DeleteIngredientAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> FinishIngredientAsync(int id, string finishedDate, CancellationToken cancellationToken = default);
    Task<bool> DeleteCatalogIngredientAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> UpdateIngredientMasterAsync(int id, string name, string unit, string? sku, string? brand, string? category, string? storage, string? note, decimal? minStock, decimal? openedShelfLifeDays, CancellationToken cancellationToken = default);
    Task<bool> ReplaceIngredientConversionsAsync(int ingredientId, IReadOnlyList<IngredientConversion> conversions, CancellationToken cancellationToken = default);
    Task<bool> UpsertIngredientConversionAsync(int ingredientId, string fromUnit, string toUnit, decimal factor, CancellationToken cancellationToken = default);
    Task<bool> UpdateIngredientInfoAsync(int id, string name, string unit, string? sku, string? brand, string? category, string? storage, string? note, decimal minStock = 0, decimal openedShelfLifeDays = 0, CancellationToken cancellationToken = default);
    Task<int?> OpenIngredientAsync(int id, decimal openQty, string openedDate, decimal shelfLifeDays, string? expiryDate, CancellationToken cancellationToken = default);
    Task<int> CountLowStockAsync(string today, CancellationToken cancellationToken = default);
}

public interface IIngredientCategoryRepository
{
    Task<IReadOnlyList<IngredientCategory>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IngredientCategory?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default);
    Task<int> AddAsync(IngredientCategory category, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(IngredientCategory category, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IIngredientScheduleRepository
{
    Task<IReadOnlyList<IngredientImportSchedule>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IngredientImportSchedule?> GetByIngredientIdAsync(int ingredientId, CancellationToken cancellationToken = default);
    Task UpsertAsync(IngredientImportSchedule schedule, CancellationToken cancellationToken = default);
    Task<bool> DeleteByIngredientIdAsync(int ingredientId, CancellationToken cancellationToken = default);
    Task MarkRunAsync(int id, string runDate, CancellationToken cancellationToken = default);
}

public interface IRecipeRepository
{
    Task<IReadOnlyList<NotebookRecipe>> GetRecipesAsync(CancellationToken cancellationToken = default);
    Task<NotebookRecipe> AddRecipeAsync(NotebookRecipe recipe, CancellationToken cancellationToken = default);
    Task<bool> UpdateRecipeAsync(NotebookRecipe recipe, CancellationToken cancellationToken = default);
    Task DeleteRecipeAsync(int id, CancellationToken cancellationToken = default);
}
