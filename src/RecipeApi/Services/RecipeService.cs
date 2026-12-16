using Microsoft.EntityFrameworkCore;
using RecipeApi.DataLayer;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.Services;

public class RecipeService(AppDbContext db) : IRecipeService
{
    public async Task<PagedResponse<RecipeSummaryResponse>> GetAllAsync(RecipeQueryParameters query)
    {
        // start with all recipes, only add a filter if it was passed in
        IQueryable<Recipe> recipes = db.Recipes;

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            recipes = recipes.Where(r =>
                r.Title.ToLower().Contains(search) ||
                (r.Description != null && r.Description.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Ingredient))
        {
            var ingredient = Ingredient.NormalizeName(query.Ingredient);
            recipes = recipes.Where(r =>
                r.RecipeIngredients.Any(ri => ri.Ingredient.Name.Contains(ingredient)));
        }

        if (query.Difficulty is not null)
        {
            recipes = recipes.Where(r => r.Difficulty == query.Difficulty);
        }

        if (query.MaxTime is not null)
        {
            recipes = recipes.Where(r => r.PrepTimeMinutes + r.CookTimeMinutes <= query.MaxTime);
        }

        var descending = query.SortDir == "desc";

        IOrderedQueryable<Recipe> sorted = query.SortBy switch
        {
            "totalTime" => descending
                ? recipes.OrderByDescending(r => r.PrepTimeMinutes + r.CookTimeMinutes)
                : recipes.OrderBy(r => r.PrepTimeMinutes + r.CookTimeMinutes),
            "createdAt" => descending
                ? recipes.OrderByDescending(r => r.CreatedAt)
                : recipes.OrderBy(r => r.CreatedAt),
            _ => descending
                ? recipes.OrderByDescending(r => r.Title)
                : recipes.OrderBy(r => r.Title)
        };

        // sort by id too so ties stay in the same order between pages
        sorted = sorted.ThenBy(r => r.Id);

        // get the total before skip/take so we can work out total pages
        var totalCount = await sorted.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

        var items = await sorted
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(r => new RecipeSummaryResponse(
                r.Id,
                r.Title,
                r.PrepTimeMinutes + r.CookTimeMinutes,
                r.Difficulty))
            .ToListAsync();

        return new PagedResponse<RecipeSummaryResponse>(items, query.Page, query.PageSize, totalCount, totalPages);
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
        var recipe = new Recipe();
        await FillRecipeAsync(recipe, request);

        // single save so everything goes in together, or nothing does
        db.Recipes.Add(recipe);
        await db.SaveChangesAsync();

        return ToDetailResponse(recipe);
    }

    public async Task<bool> UpdateAsync(int id, CreateRecipeRequest request)
    {
        var recipe = await db.Recipes
            .Include(r => r.RecipeIngredients)
            .Include(r => r.Steps)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (recipe is null)
        {
            return false;
        }

        // put replaces everything, so clear out the old ingredients and steps first
        recipe.RecipeIngredients.Clear();
        recipe.Steps.Clear();
        await FillRecipeAsync(recipe, request);

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var recipe = await db.Recipes.FindAsync(id);

        if (recipe is null)
        {
            return false;
        }

        // cascade delete takes care of the steps and ingredient links
        db.Recipes.Remove(recipe);
        await db.SaveChangesAsync();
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
