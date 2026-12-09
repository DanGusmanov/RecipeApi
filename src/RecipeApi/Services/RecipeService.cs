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
