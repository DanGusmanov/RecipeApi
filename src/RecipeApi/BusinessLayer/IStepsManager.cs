using RecipeApi.Dtos;

namespace RecipeApi.BusinessLayer;

public interface IStepsManager
{
    // null means the recipe doesn't exist
    Task<List<StepResponse>?> GetAllAsync(int recipeId);
    Task<StepResponse?> GetByIdAsync(int recipeId, int stepId);
    Task<StepResponse?> CreateAsync(int recipeId, StepRequest request);

    // false means the step wasn't found
    Task<bool> UpdateAsync(int recipeId, int stepId, StepRequest request);
    Task<bool> DeleteAsync(int recipeId, int stepId);
}
