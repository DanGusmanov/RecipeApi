using Moq;
using RecipeApi.BusinessLayer;
using RecipeApi.DataLayer;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.UnitTests.BusinessLayer;

// The repository is faked with Moq, so these only test the manager's rules, no database
public class IngredientsManagerTests
{
    private readonly Mock<IIngredientRepository> _repository = new();
    private readonly IngredientsManager _manager;

    public IngredientsManagerTests()
    {
        _manager = new IngredientsManager(_repository.Object);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEveryIngredient()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync(
        [
            new Ingredient { Id = 1, Name = "butter" },
            new Ingredient { Id = 2, Name = "garlic" }
        ]);

        var result = await _manager.GetAllAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(new IngredientResponse(2, "garlic"), result[1]);
    }

    [Fact]
    public async Task GetByIdAsync_MissingId_ReturnsNull()
    {
        _repository.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Ingredient?)null);

        var result = await _manager.GetByIdAsync(99);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_NewName_SavesItTrimmedAndLowercase()
    {
        var result = await _manager.CreateAsync(new CreateIngredientRequest("  Smoked Paprika "));

        Assert.Equal("smoked paprika", result!.Name);
        _repository.Verify(r => r.AddAsync(It.Is<Ingredient>(i => i.Name == "smoked paprika")), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_NameAlreadyExists_ReturnsNullAndDoesNotSave()
    {
        _repository.Setup(r => r.NameExistsAsync("garlic")).ReturnsAsync(true);

        var result = await _manager.CreateAsync(new CreateIngredientRequest("Garlic"));

        Assert.Null(result);
        _repository.Verify(r => r.AddAsync(It.IsAny<Ingredient>()), Times.Never);
    }
}
