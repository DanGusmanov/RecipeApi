using RecipeApi.Models;

namespace RecipeApi.DataLayer;

public interface IIngredientRepository
{
    Task<List<Ingredient>> GetAllAsync();
    Task<Ingredient?> GetByIdAsync(int id);
    Task<bool> NameExistsAsync(string name);
    Task<List<Ingredient>> GetByNamesAsync(List<string> names);
    Task AddAsync(Ingredient ingredient);
}
