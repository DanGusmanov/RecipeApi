using System.Net.Http.Json;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.Tests;

// Read only tests against the 7 seeded recipes
public class RecipeQueryTests : IDisposable
{
    private readonly CustomWebApplicationFactory _factory = new();
    private readonly HttpClient _client;

    public RecipeQueryTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task<PagedResponse<RecipeSummaryResponse>> GetRecipesAsync(string url)
    {
        var result = await _client.GetFromJsonAsync<PagedResponse<RecipeSummaryResponse>>(
            url, CustomWebApplicationFactory.JsonOptions);
        return result!;
    }

    [Fact]
    public async Task MaxTime_ReturnsOnlyQuickRecipes()
    {
        var result = await GetRecipesAsync("/api/recipes?maxTime=30");

        // 5 seeded recipes are 30 min or less
        Assert.Equal(5, result.TotalCount);
        Assert.All(result.Items, r => Assert.True(r.TotalTimeMinutes <= 30));
    }

    [Fact]
    public async Task Difficulty_ReturnsOnlyThatDifficulty()
    {
        var result = await GetRecipesAsync("/api/recipes?difficulty=Hard");

        var recipe = Assert.Single(result.Items);
        Assert.Equal("Beef Wellington", recipe.Title);
        Assert.Equal(Difficulty.Hard, recipe.Difficulty);
    }

    [Fact]
    public async Task Paging_ReturnsCorrectTotals()
    {
        var result = await GetRecipesAsync("/api/recipes?pageSize=3&page=3");

        // 7 recipes, 3 per page = 3 pages, last page only has 1
        Assert.Equal(7, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Single(result.Items);
    }
}
