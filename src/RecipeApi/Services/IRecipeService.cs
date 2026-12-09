using RecipeApi.Dtos;

namespace RecipeApi.Services;

public interface IRecipeService
{
    Task<PagedResponse<RecipeSummaryResponse>> GetAllAsync(RecipeQueryParameters query);
    Task<RecipeDetailResponse?> GetByIdAsync(int id);
    Task<RecipeDetailResponse> CreateAsync(CreateRecipeRequest request);
    Task<bool> UpdateAsync(int id, CreateRecipeRequest request);
    Task<bool> DeleteAsync(int id);
}
