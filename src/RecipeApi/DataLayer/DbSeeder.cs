using RecipeApi.Models;

namespace RecipeApi.DataLayer;

public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        // Only seed an empty database so restarting the app doesn't add duplicates
        if (db.Recipes.Any())
        {
            return;
        }

        // Shared ingredients so "garlic" is only created once across all recipes
        var ingredients = new Dictionary<string, Ingredient>();

        Ingredient GetIngredient(string name)
        {
            if (!ingredients.TryGetValue(name, out var ingredient))
            {
                ingredient = new Ingredient { Name = name };
                ingredients[name] = ingredient;
            }
            return ingredient;
        }

        Recipe CreateRecipe(
            string title, string description, int prep, int cook, int servings, Difficulty difficulty,
            (string Name, decimal Quantity, string Unit)[] items, string[] steps)
        {
            return new Recipe
            {
                Title = title,
                Description = description,
                PrepTimeMinutes = prep,
                CookTimeMinutes = cook,
                Servings = servings,
                Difficulty = difficulty,
                RecipeIngredients = items.Select(i => new RecipeIngredient
                {
                    Ingredient = GetIngredient(i.Name),
                    Quantity = i.Quantity,
                    Unit = i.Unit
                }).ToList(),
                Steps = steps.Select((text, index) => new Step
                {
                    StepNumber = index + 1,
                    Instruction = text
                }).ToList()
            };
        }

        var recipes = new List<Recipe>
        {
            CreateRecipe("Garlic Butter Pasta", "Quick weeknight pasta with garlic and butter.", 5, 15, 2, Difficulty.Easy,
                [("spaghetti", 200, "g"), ("butter", 3, "tbsp"), ("garlic", 4, "cloves"), ("parmesan", 30, "g")],
                [
                    "Boil the pasta in salted water until al dente.",
                    "Melt the butter and cook the minced garlic for 2 minutes.",
                    "Toss the pasta with the garlic butter and top with parmesan."
                ]),

            CreateRecipe("Chicken Stir Fry", "Chicken and vegetables in a soy ginger sauce.", 15, 10, 4, Difficulty.Medium,
                [("chicken breast", 500, "g"), ("bell pepper", 2, "whole"), ("broccoli", 200, "g"),
                 ("soy sauce", 3, "tbsp"), ("ginger", 1, "tbsp"), ("garlic", 2, "cloves")],
                [
                    "Slice the chicken and vegetables into thin strips.",
                    "Stir fry the chicken in a hot pan until cooked through, then set aside.",
                    "Cook the vegetables with the garlic and ginger for 3 to 4 minutes.",
                    "Add the chicken back with the soy sauce and toss to coat."
                ]),

            CreateRecipe("Fluffy Pancakes", "Classic breakfast pancakes.", 10, 15, 4, Difficulty.Easy,
                [("flour", 200, "g"), ("milk", 300, "ml"), ("egg", 1, "whole"),
                 ("sugar", 2, "tbsp"), ("baking powder", 2, "tsp"), ("butter", 2, "tbsp")],
                [
                    "Whisk the flour, sugar and baking powder together.",
                    "Add the milk, egg and melted butter and mix until just combined.",
                    "Cook ladlefuls of batter in a hot pan until bubbles form, then flip."
                ]),

            CreateRecipe("Greek Salad", "Fresh salad with feta and olives.", 15, 0, 2, Difficulty.Easy,
                [("tomato", 3, "whole"), ("cucumber", 1, "whole"), ("red onion", 0.5m, "whole"),
                 ("feta", 150, "g"), ("olives", 50, "g"), ("olive oil", 2, "tbsp")],
                [
                    "Chop the tomatoes, cucumber and onion into bite sized pieces.",
                    "Add the olives and crumble the feta on top.",
                    "Drizzle with olive oil and season with salt and pepper."
                ]),

            CreateRecipe("Beef Chili", "Slow cooked chili with beans.", 20, 90, 6, Difficulty.Medium,
                [("ground beef", 750, "g"), ("kidney beans", 400, "g"), ("canned tomatoes", 800, "g"),
                 ("onion", 1, "whole"), ("garlic", 3, "cloves"), ("chili powder", 2, "tbsp")],
                [
                    "Brown the beef in a large pot, then drain the fat.",
                    "Add the onion and garlic and cook until soft.",
                    "Stir in the chili powder, tomatoes and beans.",
                    "Simmer on low heat for 90 minutes, stirring occasionally."
                ]),

            CreateRecipe("Beef Wellington", "Beef fillet wrapped in mushroom duxelles and puff pastry.", 60, 45, 6, Difficulty.Hard,
                [("beef fillet", 1, "kg"), ("mushrooms", 500, "g"), ("puff pastry", 500, "g"),
                 ("prosciutto", 12, "slices"), ("egg", 1, "whole"), ("butter", 2, "tbsp")],
                [
                    "Sear the beef on all sides and let it cool.",
                    "Blend the mushrooms and cook them down in butter until dry.",
                    "Lay out the prosciutto, spread the mushrooms over it and roll it around the beef.",
                    "Wrap in puff pastry, brush with beaten egg and chill for 20 minutes.",
                    "Bake at 200C for 40 to 45 minutes and rest before slicing."
                ]),

            CreateRecipe("Guacamole", "Simple avocado dip.", 10, 0, 4, Difficulty.Easy,
                [("avocado", 3, "whole"), ("lime", 1, "whole"), ("red onion", 0.25m, "whole"),
                 ("tomato", 1, "whole"), ("cilantro", 2, "tbsp")],
                [
                    "Mash the avocados in a bowl.",
                    "Stir in the lime juice, diced onion, tomato and cilantro.",
                    "Season with salt to taste."
                ])
        };

        db.Recipes.AddRange(recipes);
        db.SaveChanges();
    }
}
