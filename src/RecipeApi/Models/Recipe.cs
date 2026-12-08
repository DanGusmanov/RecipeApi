namespace RecipeApi.Models;

public class Recipe
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public int PrepTimeMinutes { get; set; }
    public int CookTimeMinutes { get; set; }
    public int Servings { get; set; }
    public Difficulty Difficulty { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<RecipeIngredient> RecipeIngredients { get; set; } = new();
    public List<Step> Steps { get; set; } = new();
}

public enum Difficulty { Easy, Medium, Hard }
