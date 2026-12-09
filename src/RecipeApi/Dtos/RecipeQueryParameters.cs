using System.ComponentModel.DataAnnotations;
using RecipeApi.Models;

namespace RecipeApi.Dtos;

// query string filters for GET /api/recipes, all optional
public class RecipeQueryParameters
{
    // searches title and description
    [MaxLength(100)]
    public string? Search { get; set; }

    // partial match so "chicken" also finds "chicken breast"
    [MaxLength(100)]
    public string? Ingredient { get; set; }

    public Difficulty? Difficulty { get; set; }

    // total minutes (prep + cook)
    [Range(1, 1440)]
    public int? MaxTime { get; set; }
}
