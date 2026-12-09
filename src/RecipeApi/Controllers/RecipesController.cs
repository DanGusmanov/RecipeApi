using Microsoft.AspNetCore.Mvc;
using RecipeApi.Dtos;
using RecipeApi.Services;

namespace RecipeApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecipesController(IRecipeService recipeService) : ControllerBase
{
    // GET /api/recipes
    [HttpGet]
    public async Task<ActionResult<List<RecipeSummaryResponse>>> GetAll()
    {
        return Ok(await recipeService.GetAllAsync());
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
}
