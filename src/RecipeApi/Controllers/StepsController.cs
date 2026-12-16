using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeApi.DataLayer;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.Controllers;

[ApiController]
[Route("api/recipes/{recipeId}/steps")]
public class StepsController(AppDbContext db) : ControllerBase
{
    // GET /api/recipes/1/steps
    [HttpGet]
    public async Task<ActionResult<List<StepResponse>>> GetAll(int recipeId)
    {
        if (!await db.Recipes.AnyAsync(r => r.Id == recipeId))
        {
            return NotFound();
        }

        var steps = await db.Steps
            .Where(s => s.RecipeId == recipeId)
            .OrderBy(s => s.StepNumber)
            .Select(s => new StepResponse(s.Id, s.StepNumber, s.Instruction))
            .ToListAsync();

        return Ok(steps);
    }

    // GET /api/recipes/1/steps/3
    [HttpGet("{stepId}")]
    public async Task<ActionResult<StepResponse>> GetById(int recipeId, int stepId)
    {
        var step = await FindStepAsync(recipeId, stepId);

        if (step is null)
        {
            return NotFound();
        }

        return Ok(new StepResponse(step.Id, step.StepNumber, step.Instruction));
    }

    // POST /api/recipes/1/steps
    [HttpPost]
    public async Task<ActionResult<StepResponse>> Create(int recipeId, StepRequest request)
    {
        if (!await db.Recipes.AnyAsync(r => r.Id == recipeId))
        {
            return NotFound();
        }

        // add new step to the end
        var lastNumber = await db.Steps
            .Where(s => s.RecipeId == recipeId)
            .MaxAsync(s => (int?)s.StepNumber) ?? 0;

        var step = new Step
        {
            RecipeId = recipeId,
            StepNumber = lastNumber + 1,
            Instruction = request.Instruction.Trim()
        };

        db.Steps.Add(step);
        await db.SaveChangesAsync();

        var response = new StepResponse(step.Id, step.StepNumber, step.Instruction);
        return CreatedAtAction(nameof(GetById), new { recipeId, stepId = step.Id }, response);
    }

    // PUT /api/recipes/1/steps/3
    [HttpPut("{stepId}")]
    public async Task<IActionResult> Update(int recipeId, int stepId, StepRequest request)
    {
        var step = await FindStepAsync(recipeId, stepId);

        if (step is null)
        {
            return NotFound();
        }

        step.Instruction = request.Instruction.Trim();
        await db.SaveChangesAsync();

        return NoContent();
    }

    // DELETE /api/recipes/1/steps/3
    [HttpDelete("{stepId}")]
    public async Task<IActionResult> Delete(int recipeId, int stepId)
    {
        var step = await FindStepAsync(recipeId, stepId);

        if (step is null)
        {
            return NotFound();
        }

        db.Steps.Remove(step);

        // shift later steps down so there's no gap (1, 2, 4 -> 1, 2, 3)
        var laterSteps = await db.Steps
            .Where(s => s.RecipeId == recipeId && s.StepNumber > step.StepNumber)
            .ToListAsync();

        foreach (var laterStep in laterSteps)
        {
            laterStep.StepNumber--;
        }

        await db.SaveChangesAsync();

        return NoContent();
    }

    // step has to belong to this recipe, otherwise 404
    private async Task<Step?> FindStepAsync(int recipeId, int stepId)
    {
        return await db.Steps.FirstOrDefaultAsync(s => s.Id == stepId && s.RecipeId == recipeId);
    }
}
