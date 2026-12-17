using RecipeApi.DataLayer;
using RecipeApi.Models;

namespace RecipeApi.UnitTests.DataLayer;

public class StepRepositoryTests : DatabaseTestBase
{
    private readonly StepRepository _repository;

    public StepRepositoryTests()
    {
        _repository = new StepRepository(Db);
    }

    // two recipes so we can check steps don't leak between them
    private async Task AddTwoRecipesAsync()
    {
        await AddDataAsync(
            new Recipe
            {
                Id = 1,
                Title = "Pasta",
                // added out of order on purpose
                Steps =
                [
                    new Step { Id = 1, StepNumber = 2, Instruction = "Drain." },
                    new Step { Id = 2, StepNumber = 1, Instruction = "Boil." },
                    new Step { Id = 3, StepNumber = 3, Instruction = "Serve." }
                ]
            },
            new Recipe
            {
                Id = 2,
                Title = "Salad",
                Steps = [new Step { Id = 4, StepNumber = 1, Instruction = "Chop." }]
            });
    }

    [Fact]
    public async Task GetForRecipeAsync_ReturnsOnlyThatRecipesStepsInOrder()
    {
        await AddTwoRecipesAsync();

        var result = await _repository.GetForRecipeAsync(1);

        Assert.Equal(["Boil.", "Drain.", "Serve."], result.Select(s => s.Instruction));
    }

    [Fact]
    public async Task GetByIdAsync_StepFromAnotherRecipe_ReturnsNull()
    {
        await AddTwoRecipesAsync();

        // step 4 belongs to recipe 2
        Assert.Null(await _repository.GetByIdAsync(1, 4));
        Assert.NotNull(await _repository.GetByIdAsync(2, 4));
    }

    [Fact]
    public async Task GetLastStepNumberAsync_ReturnsHighestOrZero()
    {
        await AddTwoRecipesAsync();
        await AddDataAsync(new Recipe { Id = 3, Title = "No steps yet" });

        Assert.Equal(3, await _repository.GetLastStepNumberAsync(1));
        Assert.Equal(0, await _repository.GetLastStepNumberAsync(3));
    }

    [Fact]
    public async Task GetStepsAfterAsync_ReturnsOnlyLaterSteps()
    {
        await AddTwoRecipesAsync();

        var result = await _repository.GetStepsAfterAsync(1, 1);

        Assert.Equal([2, 3], result.Select(s => s.StepNumber).Order());
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheStep()
    {
        await AddTwoRecipesAsync();
        var step = await _repository.GetByIdAsync(1, 3);

        await _repository.DeleteAsync(step!);

        Assert.Null(await _repository.GetByIdAsync(1, 3));
        Assert.Equal(2, (await _repository.GetForRecipeAsync(1)).Count);
    }
}
