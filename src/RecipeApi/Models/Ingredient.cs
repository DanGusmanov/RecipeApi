namespace RecipeApi.Models;

public class Ingredient
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    public List<RecipeIngredient> RecipeIngredients { get; set; } = new();

    // names are stored trimmed and lowercase so "Garlic " and "garlic" are the same ingredient
    public static string NormalizeName(string name) => name.Trim().ToLowerInvariant();
}
