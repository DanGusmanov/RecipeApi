using System.Net;
using System.Net.Http.Json;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.Tests;

// xUnit creates a new instance per test so every test gets a fresh db
public class RecipesCrudTests : IDisposable
{
    private readonly CustomWebApplicationFactory _factory = new();
    private readonly HttpClient _client;

    public RecipesCrudTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    // Valid recipe to reuse, tests can change the title or ingredient
    private static CreateRecipeRequest NewRecipe(string title = "Test Toast", string ingredientName = "bread")
    {
        return new CreateRecipeRequest(
            Title: title,
            Description: "Just toast.",
            PrepTimeMinutes: 1,
            CookTimeMinutes: 3,
            Servings: 1,
            Difficulty: Difficulty.Easy,
            Ingredients: [new RecipeIngredientRequest(ingredientName, 2, "slices")],
            Steps: ["Put the bread in the toaster.", "Eat it."]);
    }

    private async Task<List<IngredientResponse>> GetIngredientsAsync()
    {
        var ingredients = await _client.GetFromJsonAsync<List<IngredientResponse>>(
            "/api/ingredients", CustomWebApplicationFactory.JsonOptions);
        return ingredients!;
    }

    [Fact]
    public async Task GetAll_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/recipes");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetById_MissingId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/recipes/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_ValidRecipe_ReturnsCreatedWithLocation()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/recipes", NewRecipe(), CustomWebApplicationFactory.JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        // location header should point to the new recipe
        var recipe = await _client.GetFromJsonAsync<RecipeDetailResponse>(
            response.Headers.Location, CustomWebApplicationFactory.JsonOptions);
        Assert.Equal("Test Toast", recipe!.Title);
        Assert.Equal(2, recipe.Steps.Count);
    }

    [Fact]
    public async Task Create_EmptyTitle_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/recipes", NewRecipe(title: ""), CustomWebApplicationFactory.JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_NewIngredient_CreatesIt()
    {
        await _client.PostAsJsonAsync(
            "/api/recipes", NewRecipe(ingredientName: "Sourdough Bread"), CustomWebApplicationFactory.JsonOptions);

        // names are saved lowercase
        var ingredients = await GetIngredientsAsync();
        Assert.Contains(ingredients, i => i.Name == "sourdough bread");
    }

    [Fact]
    public async Task Create_ExistingIngredient_ReusesIt()
    {
        var countBefore = (await GetIngredientsAsync()).Count;

        // garlic is already seeded, capital G on purpose
        await _client.PostAsJsonAsync(
            "/api/recipes", NewRecipe(ingredientName: "Garlic"), CustomWebApplicationFactory.JsonOptions);

        var ingredients = await GetIngredientsAsync();
        Assert.Equal(countBefore, ingredients.Count);
        Assert.Single(ingredients, i => i.Name == "garlic");
    }

    [Fact]
    public async Task Update_ExistingRecipe_ReturnsNoContent()
    {
        var response = await _client.PutAsJsonAsync(
            "/api/recipes/1", NewRecipe(title: "Updated Pasta"), CustomWebApplicationFactory.JsonOptions);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var recipe = await _client.GetFromJsonAsync<RecipeDetailResponse>(
            "/api/recipes/1", CustomWebApplicationFactory.JsonOptions);
        Assert.Equal("Updated Pasta", recipe!.Title);
        // PUT should replace the ingredients, not add to them
        Assert.Single(recipe.Ingredients);
    }

    [Fact]
    public async Task Update_MissingId_ReturnsNotFound()
    {
        var response = await _client.PutAsJsonAsync(
            "/api/recipes/9999", NewRecipe(), CustomWebApplicationFactory.JsonOptions);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ThenGet_ReturnsNotFound()
    {
        var deleteResponse = await _client.DeleteAsync("/api/recipes/1");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync("/api/recipes/1");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }
}
