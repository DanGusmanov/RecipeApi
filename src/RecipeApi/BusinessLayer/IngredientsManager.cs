using RecipeApi.DataLayer;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.BusinessLayer;

// Business rules for ingredients, calls the repository for anything database related
public class IngredientsManager(IIngredientRepository ingredientRepository) : IIngredientsManager
{
    public async Task<List<IngredientResponse>> GetAllAsync()
    {
        var ingredients = await ingredientRepository.GetAllAsync();
        return ingredients.Select(ToResponse).ToList();
    }

    public async Task<IngredientResponse?> GetByIdAsync(int id)
    {
        var ingredient = await ingredientRepository.GetByIdAsync(id);
        return ingredient is null ? null : ToResponse(ingredient);
    }

    public async Task<IngredientResponse?> CreateAsync(CreateIngredientRequest request)
    {
        var name = Ingredient.NormalizeName(request.Name);

        // no duplicate names, controller turns null into a 409
        if (await ingredientRepository.NameExistsAsync(name))
        {
            return null;
        }

        var ingredient = new Ingredient { Name = name };
        await ingredientRepository.AddAsync(ingredient);

        return ToResponse(ingredient);
    }

    private static IngredientResponse ToResponse(Ingredient ingredient)
    {
        return new IngredientResponse(ingredient.Id, ingredient.Name);
    }
}
