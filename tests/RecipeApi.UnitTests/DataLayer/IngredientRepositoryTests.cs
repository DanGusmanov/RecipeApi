using RecipeApi.DataLayer;
using RecipeApi.Models;

namespace RecipeApi.UnitTests.DataLayer;

public class IngredientRepositoryTests : DatabaseTestBase
{
    private readonly IngredientRepository _repository;

    public IngredientRepositoryTests()
    {
        _repository = new IngredientRepository(Db);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsIngredientsSortedByName()
    {
        await AddDataAsync(
            new Ingredient { Name = "onion" },
            new Ingredient { Name = "butter" },
            new Ingredient { Name = "garlic" });

        var result = await _repository.GetAllAsync();

        Assert.Equal(["butter", "garlic", "onion"], result.Select(i => i.Name));
    }

    [Fact]
    public async Task NameExistsAsync_OnlyMatchesTheExactName()
    {
        await AddDataAsync(new Ingredient { Name = "garlic" });

        Assert.True(await _repository.NameExistsAsync("garlic"));
        Assert.False(await _repository.NameExistsAsync("garlic powder"));
    }

    [Fact]
    public async Task GetByNamesAsync_ReturnsOnlyTheOnesThatExist()
    {
        await AddDataAsync(
            new Ingredient { Name = "butter" },
            new Ingredient { Name = "garlic" },
            new Ingredient { Name = "onion" });

        var result = await _repository.GetByNamesAsync(["garlic", "onion", "saffron"]);

        Assert.Equal(["garlic", "onion"], result.Select(i => i.Name).Order());
    }

    [Fact]
    public async Task AddAsync_SavesTheIngredient()
    {
        var ingredient = new Ingredient { Name = "basil" };

        await _repository.AddAsync(ingredient);

        // the database gives it an id when it's saved
        Assert.NotEqual(0, ingredient.Id);
        Assert.True(await _repository.NameExistsAsync("basil"));
    }
}
