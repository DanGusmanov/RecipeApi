using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeApi.Data;
using RecipeApi.Dtos;
using RecipeApi.Models;

namespace RecipeApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IngredientsController(AppDbContext db) : ControllerBase
{
    // GET /api/ingredients
    [HttpGet]
    public async Task<ActionResult<List<IngredientResponse>>> GetAll()
    {
        var ingredients = await db.Ingredients
            .OrderBy(i => i.Name)
            .Select(i => new IngredientResponse(i.Id, i.Name))
            .ToListAsync();

        return Ok(ingredients);
    }

    // GET /api/ingredients/5
    [HttpGet("{id}")]
    public async Task<ActionResult<IngredientResponse>> GetById(int id)
    {
        var ingredient = await db.Ingredients.FindAsync(id);

        if (ingredient is null)
        {
            return NotFound();
        }

        return Ok(new IngredientResponse(ingredient.Id, ingredient.Name));
    }

    // POST /api/ingredients
    [HttpPost]
    public async Task<ActionResult<IngredientResponse>> Create(CreateIngredientRequest request)
    {
        // Store names the same way every time so "Garlic " and "garlic" match
        var name = request.Name.Trim().ToLower();

        if (name.Length == 0)
        {
            return BadRequest("Name cannot be empty.");
        }

        if (await db.Ingredients.AnyAsync(i => i.Name == name))
        {
            return Conflict($"Ingredient '{name}' already exists.");
        }

        var ingredient = new Ingredient { Name = name };
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync();

        var response = new IngredientResponse(ingredient.Id, ingredient.Name);
        return CreatedAtAction(nameof(GetById), new { id = ingredient.Id }, response);
    }
}
