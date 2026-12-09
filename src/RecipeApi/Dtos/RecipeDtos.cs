using System.ComponentModel.DataAnnotations;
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

public record RecipeIngredientRequest(
    [Required, MaxLength(100)] string Name,
    [Range(0.01, 10000)] decimal Quantity,
    [Required, MaxLength(30)] string Unit);

public record CreateRecipeRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? Description,
    [Range(0, 1440)] int PrepTimeMinutes,
    [Range(0, 1440)] int CookTimeMinutes,
    [Range(1, 100)] int Servings,
    Difficulty Difficulty,
    [Required, MinLength(1)] List<RecipeIngredientRequest> Ingredients,
    [Required, MinLength(1)] List<string> Steps) : IValidatableObject
{
    // checks that need the whole request, not just one field
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // "Garlic" and "garlic " would both point at the same ingredient row
        var duplicates = (Ingredients ?? [])
            .GroupBy(i => Ingredient.NormalizeName(i.Name ?? ""))
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (duplicates.Count > 0)
        {
            yield return new ValidationResult(
                $"Ingredients are listed more than once: {string.Join(", ", duplicates)}",
                [nameof(Ingredients)]);
        }

        if ((Steps ?? []).Any(string.IsNullOrWhiteSpace))
        {
            yield return new ValidationResult("Steps cannot be empty.", [nameof(Steps)]);
        }
    }
}
