using RecipeApi.Models;

namespace RecipeApi.DataLayer;

public interface IStepRepository
{
    Task<bool> RecipeExistsAsync(int recipeId);
    Task<List<Step>> GetForRecipeAsync(int recipeId);
    Task<Step?> GetByIdAsync(int recipeId, int stepId);
    Task<int> GetLastStepNumberAsync(int recipeId);
    Task<List<Step>> GetStepsAfterAsync(int recipeId, int stepNumber);
    Task AddAsync(Step step);
    Task UpdateAsync(Step step);
    Task DeleteAsync(Step step);
}
