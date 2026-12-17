using RecipeApi.Dtos;

namespace RecipeApi.BusinessLayer;

public interface IRecipesManager
{
    Task<PagedResponse<RecipeSummaryResponse>> GetAllAsync(RecipeQueryParameters query);
    Task<RecipeDetailResponse?> GetByIdAsync(int id);
    Task<RecipeDetailResponse> CreateAsync(CreateRecipeRequest request);

    // false means the recipe wasn't found
    Task<bool> UpdateAsync(int id, CreateRecipeRequest request);
    Task<bool> DeleteAsync(int id);
}
