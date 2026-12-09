using System.ComponentModel.DataAnnotations;

namespace RecipeApi.Dtos;

public record StepRequest(
    [Required, MaxLength(1000)] string Instruction);
