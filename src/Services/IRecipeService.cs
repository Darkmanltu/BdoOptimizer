using BdoOptimizer.Contracts;

namespace BdoOptimizer.Services;

public interface IRecipeService
{
    Task<PagedResponse<RecipeResponse>> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task<PagedResponse<RecipeSearchResult>> SearchAsync(
        string? name, int? ingredientItemId, int page, int pageSize, CancellationToken cancellationToken);
    Task<RecipeResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<(ServiceResult Result, int Id)> CreateAsync(RecipeRequest request, CancellationToken cancellationToken);
    Task<ServiceResult> UpdateAsync(int id, RecipeRequest request, CancellationToken cancellationToken);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult> SetIngredientAsync(int id, int itemId, int quantity, CancellationToken cancellationToken);
    Task<ServiceResult> DeleteIngredientAsync(int id, int itemId, CancellationToken cancellationToken);
}
