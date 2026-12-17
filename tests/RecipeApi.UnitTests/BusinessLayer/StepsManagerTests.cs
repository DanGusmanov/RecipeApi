using Moq;
using RecipeApi.BusinessLayer;
using RecipeApi.DataLayer;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.UnitTests.BusinessLayer;

public class StepsManagerTests
{
    private readonly Mock<IStepRepository> _repository = new();
    private readonly StepsManager _manager;

    public StepsManagerTests()
    {
        _manager = new StepsManager(_repository.Object);
    }

    [Fact]
    public async Task GetAllAsync_MissingRecipe_ReturnsNull()
    {
        _repository.Setup(r => r.RecipeExistsAsync(99)).ReturnsAsync(false);

        var result = await _manager.GetAllAsync(99);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_AddsStepToTheEnd()
    {
        _repository.Setup(r => r.RecipeExistsAsync(1)).ReturnsAsync(true);
        _repository.Setup(r => r.GetLastStepNumberAsync(1)).ReturnsAsync(3);

        var result = await _manager.CreateAsync(1, new StepRequest("  Serve hot. "));

        // recipe has 3 steps so the new one is step 4
        Assert.Equal(4, result!.StepNumber);
        Assert.Equal("Serve hot.", result.Instruction);
        _repository.Verify(r => r.AddAsync(It.Is<Step>(s => s.RecipeId == 1 && s.StepNumber == 4)), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_MissingRecipe_ReturnsNullAndDoesNotSave()
    {
        _repository.Setup(r => r.RecipeExistsAsync(99)).ReturnsAsync(false);

        var result = await _manager.CreateAsync(99, new StepRequest("Stir."));

        Assert.Null(result);
        _repository.Verify(r => r.AddAsync(It.IsAny<Step>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_MissingStep_ReturnsFalse()
    {
        _repository.Setup(r => r.GetByIdAsync(1, 99)).ReturnsAsync((Step?)null);

        var result = await _manager.UpdateAsync(1, 99, new StepRequest("Stir."));

        Assert.False(result);
        _repository.Verify(r => r.UpdateAsync(It.IsAny<Step>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_MovesLaterStepsUp()
    {
        var step2 = new Step { Id = 2, RecipeId = 1, StepNumber = 2 };
        var step3 = new Step { Id = 3, RecipeId = 1, StepNumber = 3 };
        var step4 = new Step { Id = 4, RecipeId = 1, StepNumber = 4 };
        _repository.Setup(r => r.GetByIdAsync(1, 2)).ReturnsAsync(step2);
        _repository.Setup(r => r.GetStepsAfterAsync(1, 2)).ReturnsAsync([step3, step4]);

        var result = await _manager.DeleteAsync(1, 2);

        // deleting step 2 means 3 and 4 become 2 and 3
        Assert.True(result);
        Assert.Equal(2, step3.StepNumber);
        Assert.Equal(3, step4.StepNumber);
        _repository.Verify(r => r.DeleteAsync(step2), Times.Once);
    }
}
