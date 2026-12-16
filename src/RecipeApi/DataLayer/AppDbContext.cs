using Microsoft.EntityFrameworkCore;
using RecipeApi.Models;

namespace RecipeApi.DataLayer;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<Step> Steps => Set<Step>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Prevent the same ingredient from being added to a recipe more than once
        modelBuilder.Entity<RecipeIngredient>()
            .HasKey(ri => new { ri.RecipeId, ri.IngredientId });

        // Ensure each ingredient has a unique name (no two separate "sugar" rows)
        modelBuilder.Entity<Ingredient>()
            .HasIndex(i => i.Name)
            .IsUnique();

        // Store difficulty as a string ("Easy") instead of its numeric enum value for better readability
        modelBuilder.Entity<Recipe>()
            .Property(r => r.Difficulty)
            .HasConversion<string>();
    }
}
