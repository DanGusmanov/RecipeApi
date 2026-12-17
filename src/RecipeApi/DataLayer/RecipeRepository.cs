using Microsoft.EntityFrameworkCore;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.DataLayer;

public class RecipeRepository(AppDbContext db) : IRecipeRepository
{
    // total matches before paging, so the manager can work out total pages
    public async Task<int> CountAsync(RecipeQueryParameters query)
    {
        return await Filter(query).CountAsync();
    }

    public async Task<List<Recipe>> GetPageAsync(RecipeQueryParameters query)
    {
        return await Sort(Filter(query), query)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();
    }

    // includes the ingredients and steps for the single recipe view
    public async Task<Recipe?> GetByIdAsync(int id)
    {
        return await db.Recipes
            .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
            .Include(r => r.Steps)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    // saves the recipe, its steps and any new ingredients all at once
    public async Task AddAsync(Recipe recipe)
    {
        db.Recipes.Add(recipe);
        await db.SaveChangesAsync();
    }

    // EF is already tracking the recipe, so just save the changes
    public async Task UpdateAsync(Recipe recipe)
    {
        await db.SaveChangesAsync();
    }

    // cascade delete takes care of the steps and ingredient links
    public async Task DeleteAsync(Recipe recipe)
    {
        db.Recipes.Remove(recipe);
        await db.SaveChangesAsync();
    }

    // start with all recipes, only add a filter if it was passed in
    private IQueryable<Recipe> Filter(RecipeQueryParameters query)
    {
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

        return recipes;
    }

    private static IQueryable<Recipe> Sort(IQueryable<Recipe> recipes, RecipeQueryParameters query)
    {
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
        return sorted.ThenBy(r => r.Id);
    }
}
