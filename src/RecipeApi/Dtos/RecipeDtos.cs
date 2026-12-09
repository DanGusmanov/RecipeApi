using RecipeApi.Models;

namespace RecipeApi.Dtos;

// list view (GET /api/recipes)
public record RecipeSummaryResponse(
    int Id,
    string Title,
    int TotalTimeMinutes,
    Difficulty Difficulty);

public record RecipeIngredientResponse(string Name, decimal Quantity, string Unit);

public record StepResponse(int Id, int StepNumber, string Instruction);

// single recipe view (GET /api/recipes/{id})
public record RecipeDetailResponse(
    int Id,
    string Title,
    string? Description,
    int PrepTimeMinutes,
    int CookTimeMinutes,
    int Servings,
    Difficulty Difficulty,
    DateTime CreatedAt,
    List<RecipeIngredientResponse> Ingredients,
    List<StepResponse> Steps);
