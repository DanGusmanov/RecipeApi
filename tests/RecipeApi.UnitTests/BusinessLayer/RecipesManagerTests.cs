using Moq;
using RecipeApi.BusinessLayer;
using RecipeApi.DataLayer;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.UnitTests.BusinessLayer;

public class RecipesManagerTests
{
    private readonly Mock<IRecipeRepository> _recipeRepository = new();
    private readonly Mock<IIngredientRepository> _ingredientRepository = new();
    private readonly RecipesManager _manager;

    public RecipesManagerTests()
    {
        _manager = new RecipesManager(_recipeRepository.Object, _ingredientRepository.Object);

        // no existing ingredients unless a test says otherwise
        _ingredientRepository.Setup(r => r.GetByNamesAsync(It.IsAny<List<string>>())).ReturnsAsync([]);
    }

    private static CreateRecipeRequest NewRequest(string ingredientName = "bread")
    {
        return new CreateRecipeRequest(
            Title: "  Toast ",
            Description: null,
            PrepTimeMinutes: 1,
            CookTimeMinutes: 3,
            Servings: 1,
            Difficulty: Difficulty.Easy,
            Ingredients: [new RecipeIngredientRequest(ingredientName, 2, " slices ")],
            Steps: ["  Toast the bread. ", "Eat it."]);
    }

    [Fact]
    public async Task GetAllAsync_WorksOutTotalPagesAndTotalTime()
    {
        var query = new RecipeQueryParameters { PageSize = 3 };
        _recipeRepository.Setup(r => r.CountAsync(query)).ReturnsAsync(7);
        _recipeRepository.Setup(r => r.GetPageAsync(query)).ReturnsAsync(
        [
            new Recipe { Id = 1, Title = "Pasta", PrepTimeMinutes = 5, CookTimeMinutes = 15 }
        ]);

        var result = await _manager.GetAllAsync(query);

        // 7 recipes, 3 per page = 3 pages
        Assert.Equal(7, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(20, result.Items[0].TotalTimeMinutes);
    }

    [Fact]
    public async Task GetByIdAsync_MissingId_ReturnsNull()
    {
        _recipeRepository.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Recipe?)null);

        var result = await _manager.GetByIdAsync(99);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_TrimsFieldsAndNumbersSteps()
    {
        var result = await _manager.CreateAsync(NewRequest());

        Assert.Equal("Toast", result.Title);
        Assert.Equal("slices", result.Ingredients[0].Unit);
        Assert.Equal([1, 2], result.Steps.Select(s => s.StepNumber));
        Assert.Equal("Toast the bread.", result.Steps[0].Instruction);
        _recipeRepository.Verify(r => r.AddAsync(It.IsAny<Recipe>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ExistingIngredient_ReusesIt()
    {
        var garlic = new Ingredient { Id = 5, Name = "garlic" };
        _ingredientRepository.Setup(r => r.GetByNamesAsync(It.IsAny<List<string>>())).ReturnsAsync([garlic]);

        Recipe? saved = null;
        _recipeRepository.Setup(r => r.AddAsync(It.IsAny<Recipe>())).Callback<Recipe>(r => saved = r);

        await _manager.CreateAsync(NewRequest(ingredientName: " Garlic "));

        // should point at the garlic we already have, not a new one
        Assert.Same(garlic, saved!.RecipeIngredients[0].Ingredient);
    }

    [Fact]
    public async Task CreateAsync_NewIngredient_CreatesItLowercase()
    {
        Recipe? saved = null;
        _recipeRepository.Setup(r => r.AddAsync(It.IsAny<Recipe>())).Callback<Recipe>(r => saved = r);

        await _manager.CreateAsync(NewRequest(ingredientName: "Sourdough Bread"));

        var ingredient = saved!.RecipeIngredients[0].Ingredient;
        Assert.Equal(0, ingredient.Id);
        Assert.Equal("sourdough bread", ingredient.Name);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesIngredientsAndSteps()
    {
        var recipe = new Recipe { Id = 1, Title = "Old" };
        recipe.RecipeIngredients.Add(new RecipeIngredient { Ingredient = new Ingredient { Name = "salt" } });
        recipe.Steps.Add(new Step { StepNumber = 1, Instruction = "Old step." });
        _recipeRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(recipe);

        var result = await _manager.UpdateAsync(1, NewRequest());

        Assert.True(result);
        Assert.Equal("Toast", recipe.Title);
        Assert.Equal("bread", Assert.Single(recipe.RecipeIngredients).Ingredient.Name);
        Assert.Equal(2, recipe.Steps.Count);
        _recipeRepository.Verify(r => r.UpdateAsync(recipe), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_MissingRecipe_ReturnsFalse()
    {
        _recipeRepository.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Recipe?)null);

        var result = await _manager.UpdateAsync(99, NewRequest());

        Assert.False(result);
        _recipeRepository.Verify(r => r.UpdateAsync(It.IsAny<Recipe>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_MissingRecipe_ReturnsFalse()
    {
        _recipeRepository.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Recipe?)null);

        var result = await _manager.DeleteAsync(99);

        Assert.False(result);
        _recipeRepository.Verify(r => r.DeleteAsync(It.IsAny<Recipe>()), Times.Never);
    }
}
