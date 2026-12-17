using Microsoft.AspNetCore.Mvc;
using RecipeApi.BusinessLayer;
using RecipeApi.Dtos;

namespace RecipeApi.Controllers;

[ApiController]
[Route("api/recipes/{recipeId}/steps")]
public class StepsController(IStepsManager stepsManager) : ControllerBase
{
    // GET /api/recipes/1/steps
    [HttpGet]
    public async Task<ActionResult<List<StepResponse>>> GetAll(int recipeId)
    {
        var steps = await stepsManager.GetAllAsync(recipeId);

        if (steps is null)
        {
            return NotFound();
        }

        return Ok(steps);
    }

    // GET /api/recipes/1/steps/3
    [HttpGet("{stepId}")]
    public async Task<ActionResult<StepResponse>> GetById(int recipeId, int stepId)
    {
        var step = await stepsManager.GetByIdAsync(recipeId, stepId);

        if (step is null)
        {
            return NotFound();
        }

        return Ok(step);
    }

    // POST /api/recipes/1/steps
    [HttpPost]
    public async Task<ActionResult<StepResponse>> Create(int recipeId, StepRequest request)
    {
        var step = await stepsManager.CreateAsync(recipeId, request);

        if (step is null)
        {
            return NotFound();
        }

        return CreatedAtAction(nameof(GetById), new { recipeId, stepId = step.Id }, step);
    }

    // PUT /api/recipes/1/steps/3
    [HttpPut("{stepId}")]
    public async Task<IActionResult> Update(int recipeId, int stepId, StepRequest request)
    {
        if (!await stepsManager.UpdateAsync(recipeId, stepId, request))
        {
            return NotFound();
        }

        return NoContent();
    }

    // DELETE /api/recipes/1/steps/3
    [HttpDelete("{stepId}")]
    public async Task<IActionResult> Delete(int recipeId, int stepId)
    {
        if (!await stepsManager.DeleteAsync(recipeId, stepId))
        {
            return NotFound();
        }

        return NoContent();
    }
}
