using Microsoft.EntityFrameworkCore;
using RecipeApi.Data;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.Services;

public class RecipeService(AppDbContext db) : IRecipeService
{
    public async Task<List<RecipeSummaryResponse>> GetAllAsync()
    {
        return await db.Recipes
            .OrderBy(r => r.Title)
            .Select(r => new RecipeSummaryResponse(
                r.Id,
                r.Title,
                r.PrepTimeMinutes + r.CookTimeMinutes,
                r.Difficulty))
            .ToListAsync();
    }

    public async Task<RecipeDetailResponse?> GetByIdAsync(int id)
    {
        var recipe = await db.Recipes
            .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
            .Include(r => r.Steps)
            .FirstOrDefaultAsync(r => r.Id == id);

        return recipe is null ? null : ToDetailResponse(recipe);
    }

    public async Task<RecipeDetailResponse> CreateAsync(CreateRecipeRequest request)
    {
        var recipe = new Recipe
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            PrepTimeMinutes = request.PrepTimeMinutes,
            CookTimeMinutes = request.CookTimeMinutes,
            Servings = request.Servings,
            Difficulty = request.Difficulty
        };

        // look up all the ingredients we already have in one query
        var names = request.Ingredients.Select(i => Ingredient.NormalizeName(i.Name)).ToList();
        var existing = await db.Ingredients
            .Where(i => names.Contains(i.Name))
            .ToDictionaryAsync(i => i.Name);

        foreach (var item in request.Ingredients)
        {
            var name = Ingredient.NormalizeName(item.Name);

            // reuse it if it exists, otherwise EF inserts the new one when we save
            if (!existing.TryGetValue(name, out var ingredient))
            {
                ingredient = new Ingredient { Name = name };
            }

            recipe.RecipeIngredients.Add(new RecipeIngredient
            {
                Ingredient = ingredient,
                Quantity = item.Quantity,
                Unit = item.Unit.Trim()
            });
        }

        // steps come in as a plain list, number them 1, 2, 3...
        recipe.Steps = request.Steps
            .Select((text, index) => new Step { StepNumber = index + 1, Instruction = text.Trim() })
            .ToList();

        // one save so the recipe, new ingredients and steps all go in together or not at all
        db.Recipes.Add(recipe);
        await db.SaveChangesAsync();

        return ToDetailResponse(recipe);
    }

    private static RecipeDetailResponse ToDetailResponse(Recipe recipe)
    {
        return new RecipeDetailResponse(
            recipe.Id,
            recipe.Title,
            recipe.Description,
            recipe.PrepTimeMinutes,
            recipe.CookTimeMinutes,
            recipe.Servings,
            recipe.Difficulty,
            // sqlite drops the utc kind, set it back so the date ends in Z
            DateTime.SpecifyKind(recipe.CreatedAt, DateTimeKind.Utc),
            recipe.RecipeIngredients
                .OrderBy(ri => ri.Ingredient.Name)
                .Select(ri => new RecipeIngredientResponse(ri.Ingredient.Name, ri.Quantity, ri.Unit))
                .ToList(),
            recipe.Steps
                .OrderBy(s => s.StepNumber)
                .Select(s => new StepResponse(s.Id, s.StepNumber, s.Instruction))
                .ToList());
    }
}
