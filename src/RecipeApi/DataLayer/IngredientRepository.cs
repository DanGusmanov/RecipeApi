using Microsoft.EntityFrameworkCore;
using RecipeApi.Models;

namespace RecipeApi.DataLayer;

// Only talks to the database, no business rules in here
public class IngredientRepository(AppDbContext db) : IIngredientRepository
{
    public async Task<List<Ingredient>> GetAllAsync()
    {
        return await db.Ingredients.OrderBy(i => i.Name).ToListAsync();
    }

    public async Task<Ingredient?> GetByIdAsync(int id)
    {
        return await db.Ingredients.FindAsync(id);
    }

    public async Task<bool> NameExistsAsync(string name)
    {
        return await db.Ingredients.AnyAsync(i => i.Name == name);
    }

    // gets all the matching ingredients in one query instead of one per name
    public async Task<List<Ingredient>> GetByNamesAsync(List<string> names)
    {
        return await db.Ingredients.Where(i => names.Contains(i.Name)).ToListAsync();
    }

    public async Task AddAsync(Ingredient ingredient)
    {
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync();
    }
}
