using Microsoft.EntityFrameworkCore;
using RecipeApi.DataLayer;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.UnitTests.DataLayer;

public class RecipeRepositoryTests : DatabaseTestBase
{
    private readonly RecipeRepository _repository;

    public RecipeRepositoryTests()
    {
        _repository = new RecipeRepository(Db);
    }

    private static Recipe MakeRecipe(int id, string title, int prep, int cook, Difficulty difficulty, string? description = null)
    {
        return new Recipe
        {
            Id = id,
            Title = title,
            Description = description,
            PrepTimeMinutes = prep,
            CookTimeMinutes = cook,
            Difficulty = difficulty
        };
    }

    // small set of recipes for the filter and sort tests
    private async Task AddRecipesAsync()
    {
        var chicken = new Ingredient { Name = "chicken breast" };

        var stirFry = MakeRecipe(1, "Chicken Stir Fry", 10, 15, Difficulty.Medium);
        stirFry.RecipeIngredients.Add(new RecipeIngredient { Ingredient = chicken, Quantity = 1, Unit = "whole" });

        await AddDataAsync(
            stirFry,
            MakeRecipe(2, "Garlic Pasta", 5, 15, Difficulty.Easy, "Quick weeknight pasta."),
            MakeRecipe(3, "Beef Wellington", 45, 60, Difficulty.Hard),
            MakeRecipe(4, "Guacamole", 10, 0, Difficulty.Easy, "Simple avocado dip."));
    }

    private async Task<List<string>> GetTitlesAsync(RecipeQueryParameters query)
    {
        var recipes = await _repository.GetPageAsync(query);
        return recipes.Select(r => r.Title).ToList();
    }

    [Fact]
    public async Task GetPageAsync_Search_MatchesTitleOrDescriptionIgnoringCase()
    {
        await AddRecipesAsync();

        // "garlic" is only in the title, "avocado" is only in the description
        Assert.Equal(["Garlic Pasta"], await GetTitlesAsync(new RecipeQueryParameters { Search = "GARLIC" }));
        Assert.Equal(["Guacamole"], await GetTitlesAsync(new RecipeQueryParameters { Search = "avocado" }));
    }

    [Fact]
    public async Task GetPageAsync_Ingredient_MatchesPartOfTheName()
    {
        await AddRecipesAsync();

        // "chicken" should find "chicken breast"
        var titles = await GetTitlesAsync(new RecipeQueryParameters { Ingredient = "Chicken" });

        Assert.Equal(["Chicken Stir Fry"], titles);
    }

    [Fact]
    public async Task GetPageAsync_DifficultyAndMaxTime_BothApply()
    {
        await AddRecipesAsync();

        var titles = await GetTitlesAsync(new RecipeQueryParameters { Difficulty = Difficulty.Easy, MaxTime = 15 });

        // garlic pasta is easy but takes 20 minutes
        Assert.Equal(["Guacamole"], titles);
    }

    [Fact]
    public async Task GetPageAsync_SortByTotalTimeDesc_LongestFirst()
    {
        await AddRecipesAsync();
        // also 10 minutes like guacamole, but has a higher id
        await AddDataAsync(MakeRecipe(5, "Avocado Toast", 5, 5, Difficulty.Easy));

        var titles = await GetTitlesAsync(new RecipeQueryParameters { SortBy = "totalTime", SortDir = "desc" });

        // 105, 25, 20, then the two 10 minute ones (same time, so id order)
        Assert.Equal(["Beef Wellington", "Chicken Stir Fry", "Garlic Pasta", "Guacamole", "Avocado Toast"], titles);
    }

    [Fact]
    public async Task GetPageAsync_ReturnsTheRightPage()
    {
        await AddRecipesAsync();

        // sorted by title: Beef, Chicken, Garlic, Guacamole
        var titles = await GetTitlesAsync(new RecipeQueryParameters { PageSize = 3, Page = 2 });

        Assert.Equal(["Guacamole"], titles);
    }

    [Fact]
    public async Task CountAsync_CountsAllMatchesNotJustOnePage()
    {
        await AddRecipesAsync();

        var count = await _repository.CountAsync(new RecipeQueryParameters { PageSize = 1, Difficulty = Difficulty.Easy });

        Assert.Equal(2, count);
    }

    [Fact]
    public async Task GetByIdAsync_IncludesIngredientsAndSteps()
    {
        var recipe = MakeRecipe(1, "Toast", 1, 3, Difficulty.Easy);
        recipe.RecipeIngredients.Add(new RecipeIngredient { Ingredient = new Ingredient { Name = "bread" }, Quantity = 2, Unit = "slices" });
        recipe.Steps.Add(new Step { StepNumber = 1, Instruction = "Toast it." });
        await AddDataAsync(recipe);

        var result = await _repository.GetByIdAsync(1);

        Assert.Equal("bread", Assert.Single(result!.RecipeIngredients).Ingredient.Name);
        Assert.Single(result.Steps);
    }

    [Fact]
    public async Task AddAsync_SavesRecipeWithNewIngredientAndSteps()
    {
        var recipe = MakeRecipe(0, "Toast", 1, 3, Difficulty.Easy);
        recipe.RecipeIngredients.Add(new RecipeIngredient { Ingredient = new Ingredient { Name = "bread" }, Quantity = 2, Unit = "slices" });
        recipe.Steps.Add(new Step { StepNumber = 1, Instruction = "Toast it." });

        await _repository.AddAsync(recipe);

        // one save puts all three in
        Assert.Equal(1, await Db.Recipes.CountAsync());
        Assert.Equal(1, await Db.Ingredients.CountAsync());
        Assert.Equal(1, await Db.Steps.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_RemovesStepsAndLinksButKeepsIngredients()
    {
        var recipe = MakeRecipe(1, "Toast", 1, 3, Difficulty.Easy);
        recipe.RecipeIngredients.Add(new RecipeIngredient { Ingredient = new Ingredient { Name = "bread" }, Quantity = 2, Unit = "slices" });
        recipe.Steps.Add(new Step { StepNumber = 1, Instruction = "Toast it." });
        await AddDataAsync(recipe);

        var loaded = await _repository.GetByIdAsync(1);
        await _repository.DeleteAsync(loaded!);

        Assert.Equal(0, await Db.Recipes.CountAsync());
        Assert.Equal(0, await Db.Steps.CountAsync());
        Assert.Equal(0, await Db.RecipeIngredients.CountAsync());
        // bread can still be used by other recipes
        Assert.Equal(1, await Db.Ingredients.CountAsync());
    }
}
