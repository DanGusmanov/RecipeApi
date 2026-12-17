using RecipeApi.DataLayer;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.BusinessLayer;

// Step numbering rules live here, the repository just reads and saves
public class StepsManager(IStepRepository stepRepository) : IStepsManager
{
    public async Task<List<StepResponse>?> GetAllAsync(int recipeId)
    {
        if (!await stepRepository.RecipeExistsAsync(recipeId))
        {
            return null;
        }

        var steps = await stepRepository.GetForRecipeAsync(recipeId);
        return steps.Select(ToResponse).ToList();
    }

    public async Task<StepResponse?> GetByIdAsync(int recipeId, int stepId)
    {
        var step = await stepRepository.GetByIdAsync(recipeId, stepId);
        return step is null ? null : ToResponse(step);
    }

    public async Task<StepResponse?> CreateAsync(int recipeId, StepRequest request)
    {
        if (!await stepRepository.RecipeExistsAsync(recipeId))
        {
            return null;
        }

        // add new step to the end
        var lastNumber = await stepRepository.GetLastStepNumberAsync(recipeId);

        var step = new Step
        {
            RecipeId = recipeId,
            StepNumber = lastNumber + 1,
            Instruction = request.Instruction.Trim()
        };

        await stepRepository.AddAsync(step);
        return ToResponse(step);
    }

    public async Task<bool> UpdateAsync(int recipeId, int stepId, StepRequest request)
    {
        var step = await stepRepository.GetByIdAsync(recipeId, stepId);

        if (step is null)
        {
            return false;
        }

        step.Instruction = request.Instruction.Trim();
        await stepRepository.UpdateAsync(step);
        return true;
    }

    public async Task<bool> DeleteAsync(int recipeId, int stepId)
    {
        var step = await stepRepository.GetByIdAsync(recipeId, stepId);

        if (step is null)
        {
            return false;
        }

        // shift later steps down so there's no gap (1, 2, 4 -> 1, 2, 3)
        var laterSteps = await stepRepository.GetStepsAfterAsync(recipeId, step.StepNumber);

        foreach (var laterStep in laterSteps)
        {
            laterStep.StepNumber--;
        }

        // the delete and the renumbering get saved together
        await stepRepository.DeleteAsync(step);
        return true;
    }

    private static StepResponse ToResponse(Step step)
    {
        return new StepResponse(step.Id, step.StepNumber, step.Instruction);
    }
}
