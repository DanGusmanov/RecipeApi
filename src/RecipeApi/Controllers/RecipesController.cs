using Microsoft.AspNetCore.Mvc;
using RecipeApi.BusinessLayer;
using RecipeApi.Dtos;

namespace RecipeApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecipesController(IRecipesManager recipesManager) : ControllerBase
{
    // GET /api/recipes?search=pasta&sortBy=totalTime&page=1
    [HttpGet]
    public async Task<ActionResult<PagedResponse<RecipeSummaryResponse>>> GetAll([FromQuery] RecipeQueryParameters query)
    {
        return Ok(await recipesManager.GetAllAsync(query));
    }

    // GET /api/recipes/5
    [HttpGet("{id}")]
    public async Task<ActionResult<RecipeDetailResponse>> GetById(int id)
    {
        var recipe = await recipesManager.GetByIdAsync(id);

        if (recipe is null)
        {
            return NotFound();
        }

        return Ok(recipe);
    }

    // POST /api/recipes
    [HttpPost]
    public async Task<ActionResult<RecipeDetailResponse>> Create(CreateRecipeRequest request)
    {
        var recipe = await recipesManager.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = recipe.Id }, recipe);
    }

    // PUT /api/recipes/5
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, CreateRecipeRequest request)
    {
        var updated = await recipesManager.UpdateAsync(id, request);

        if (!updated)
        {
            return NotFound();
        }

        return NoContent();
    }

    // DELETE /api/recipes/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await recipesManager.DeleteAsync(id);

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
