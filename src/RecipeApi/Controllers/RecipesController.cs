using Microsoft.AspNetCore.Mvc;
using RecipeApi.Dtos;
using RecipeApi.Services;

namespace RecipeApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecipesController(IRecipeService recipeService) : ControllerBase
{
    // GET /api/recipes?search=pasta&sortBy=totalTime&page=1
    [HttpGet]
    public async Task<ActionResult<PagedResponse<RecipeSummaryResponse>>> GetAll([FromQuery] RecipeQueryParameters query)
    {
        return Ok(await recipeService.GetAllAsync(query));
    }

    // GET /api/recipes/5
    [HttpGet("{id}")]
    public async Task<ActionResult<RecipeDetailResponse>> GetById(int id)
    {
        var recipe = await recipeService.GetByIdAsync(id);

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
        var recipe = await recipeService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = recipe.Id }, recipe);
    }

    // PUT /api/recipes/5
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, CreateRecipeRequest request)
    {
        var updated = await recipeService.UpdateAsync(id, request);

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
        var deleted = await recipeService.DeleteAsync(id);

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
