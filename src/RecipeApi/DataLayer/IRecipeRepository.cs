using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.DataLayer;

public interface IRecipeRepository
{
    Task<int> CountAsync(RecipeQueryParameters query);
    Task<List<Recipe>> GetPageAsync(RecipeQueryParameters query);
    Task<Recipe?> GetByIdAsync(int id);
    Task AddAsync(Recipe recipe);
    Task UpdateAsync(Recipe recipe);
    Task DeleteAsync(Recipe recipe);
}
