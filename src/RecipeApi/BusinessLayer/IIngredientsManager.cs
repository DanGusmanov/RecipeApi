using RecipeApi.Dtos;

namespace RecipeApi.BusinessLayer;

public interface IIngredientsManager
{
    Task<List<IngredientResponse>> GetAllAsync();
    Task<IngredientResponse?> GetByIdAsync(int id);

    // returns null if an ingredient with that name already exists
    Task<IngredientResponse?> CreateAsync(CreateIngredientRequest request);
}
