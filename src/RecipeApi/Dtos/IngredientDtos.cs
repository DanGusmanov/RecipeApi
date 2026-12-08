using System.ComponentModel.DataAnnotations;

namespace RecipeApi.Dtos;

public record IngredientResponse(int Id, string Name);

public record CreateIngredientRequest(
    [Required, MaxLength(100)] string Name);
