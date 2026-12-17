using RecipeApi.DataLayer;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.BusinessLayer;

// Recipe rules live here, uses the recipe and ingredient repositories for the database
public class RecipesManager(
    IRecipeRepository recipeRepository,
    IIngredientRepository ingredientRepository) : IRecipesManager
{
    public async Task<PagedResponse<RecipeSummaryResponse>> GetAllAsync(RecipeQueryParameters query)
    {
        var totalCount = await recipeRepository.CountAsync(query);
        var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

        var recipes = await recipeRepository.GetPageAsync(query);
        var items = recipes
            .Select(r => new RecipeSummaryResponse(
                r.Id,
                r.Title,
                r.PrepTimeMinutes + r.CookTimeMinutes,
                r.Difficulty))
            .ToList();

        return new PagedResponse<RecipeSummaryResponse>(items, query.Page, query.PageSize, totalCount, totalPages);
    }

    public async Task<RecipeDetailResponse?> GetByIdAsync(int id)
    {
        var recipe = await recipeRepository.GetByIdAsync(id);
        return recipe is null ? null : ToDetailResponse(recipe);
    }

    public async Task<RecipeDetailResponse> CreateAsync(CreateRecipeRequest request)
    {
        var recipe = new Recipe();
        await FillRecipeAsync(recipe, request);

        // single save so everything goes in together, or nothing does
        await recipeRepository.AddAsync(recipe);

        return ToDetailResponse(recipe);
    }

    public async Task<bool> UpdateAsync(int id, CreateRecipeRequest request)
    {
        var recipe = await recipeRepository.GetByIdAsync(id);

        if (recipe is null)
        {
            return false;
        }

        // put replaces everything, so clear out the old ingredients and steps first
        recipe.RecipeIngredients.Clear();
        recipe.Steps.Clear();
        await FillRecipeAsync(recipe, request);

        await recipeRepository.UpdateAsync(recipe);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var recipe = await recipeRepository.GetByIdAsync(id);

        if (recipe is null)
        {
            return false;
        }

        await recipeRepository.DeleteAsync(recipe);
        return true;
    }

    // used by both create and update
    private async Task FillRecipeAsync(Recipe recipe, CreateRecipeRequest request)
    {
        recipe.Title = request.Title.Trim();
        recipe.Description = request.Description?.Trim();
        recipe.PrepTimeMinutes = request.PrepTimeMinutes;
        recipe.CookTimeMinutes = request.CookTimeMinutes;
        recipe.Servings = request.Servings;
        recipe.Difficulty = request.Difficulty;

        // look up all the ingredients we already have in one query
        var names = request.Ingredients.Select(i => Ingredient.NormalizeName(i.Name)).ToList();
        var existing = (await ingredientRepository.GetByNamesAsync(names)).ToDictionary(i => i.Name);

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
        for (var i = 0; i < request.Steps.Count; i++)
        {
            recipe.Steps.Add(new Step { StepNumber = i + 1, Instruction = request.Steps[i].Trim() });
        }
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
