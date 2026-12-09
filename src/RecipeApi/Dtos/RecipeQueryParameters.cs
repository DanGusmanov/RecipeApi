using System.ComponentModel.DataAnnotations;
using RecipeApi.Models;

namespace RecipeApi.Dtos;

// query string options for GET /api/recipes, all optional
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

    [AllowedValues("title", "totalTime", "createdAt")]
    public string SortBy { get; set; } = "title";

    [AllowedValues("asc", "desc")]
    public string SortDir { get; set; } = "asc";

    [Range(1, 10000)]
    public int Page { get; set; } = 1;

    // max 50 so nobody can pull the whole table in one go
    [Range(1, 50)]
    public int PageSize { get; set; } = 10;
}
