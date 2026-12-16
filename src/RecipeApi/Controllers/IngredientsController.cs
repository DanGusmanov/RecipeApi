using Microsoft.AspNetCore.Mvc;
using RecipeApi.BusinessLayer;
using RecipeApi.Dtos;

namespace RecipeApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IngredientsController(IIngredientsManager ingredientsManager) : ControllerBase
{
    // GET /api/ingredients
    [HttpGet]
    public async Task<ActionResult<List<IngredientResponse>>> GetAll()
    {
        return Ok(await ingredientsManager.GetAllAsync());
    }

    // GET /api/ingredients/5
    [HttpGet("{id}")]
    public async Task<ActionResult<IngredientResponse>> GetById(int id)
    {
        var ingredient = await ingredientsManager.GetByIdAsync(id);

        if (ingredient is null)
        {
            return NotFound();
        }

        return Ok(ingredient);
    }

    // POST /api/ingredients
    [HttpPost]
    public async Task<ActionResult<IngredientResponse>> Create(CreateIngredientRequest request)
    {
        var ingredient = await ingredientsManager.CreateAsync(request);

        if (ingredient is null)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Ingredient already exists",
                detail: $"Ingredient '{request.Name.Trim()}' already exists.");
        }

        return CreatedAtAction(nameof(GetById), new { id = ingredient.Id }, ingredient);
    }
}
