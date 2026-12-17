using Microsoft.EntityFrameworkCore;
using RecipeApi.Models;

namespace RecipeApi.DataLayer;

public class StepRepository(AppDbContext db) : IStepRepository
{
    public async Task<bool> RecipeExistsAsync(int recipeId)
    {
        return await db.Recipes.AnyAsync(r => r.Id == recipeId);
    }

    public async Task<List<Step>> GetForRecipeAsync(int recipeId)
    {
        return await db.Steps
            .Where(s => s.RecipeId == recipeId)
            .OrderBy(s => s.StepNumber)
            .ToListAsync();
    }

    // step has to belong to this recipe, otherwise null
    public async Task<Step?> GetByIdAsync(int recipeId, int stepId)
    {
        return await db.Steps.FirstOrDefaultAsync(s => s.Id == stepId && s.RecipeId == recipeId);
    }

    // 0 if the recipe has no steps yet
    public async Task<int> GetLastStepNumberAsync(int recipeId)
    {
        return await db.Steps
            .Where(s => s.RecipeId == recipeId)
            .MaxAsync(s => (int?)s.StepNumber) ?? 0;
    }

    public async Task<List<Step>> GetStepsAfterAsync(int recipeId, int stepNumber)
    {
        return await db.Steps
            .Where(s => s.RecipeId == recipeId && s.StepNumber > stepNumber)
            .ToListAsync();
    }

    public async Task AddAsync(Step step)
    {
        db.Steps.Add(step);
        await db.SaveChangesAsync();
    }

    // EF is already tracking the step, so just save the changes
    public async Task UpdateAsync(Step step)
    {
        await db.SaveChangesAsync();
    }

    // also saves any other tracked changes (like renumbered steps) in the same save
    public async Task DeleteAsync(Step step)
    {
        db.Steps.Remove(step);
        await db.SaveChangesAsync();
    }
}
