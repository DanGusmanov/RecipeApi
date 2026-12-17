# Recipe API

[![CI](https://github.com/DanGusmanov/RecipeApi/actions/workflows/ci.yml/badge.svg)](https://github.com/DanGusmanov/RecipeApi/actions/workflows/ci.yml)

A REST API for recipes, ingredients and cooking steps, built with C#, ASP.NET Core and Entity Framework Core.

I've spent the last 4 years building WordPress themes and using APIs from the front end. I built this to learn how the back end side works.

Features:

- Create a recipe with all its ingredients and steps in one request
- Search, filter, sort and page through recipes
- Add, edit and remove steps on a recipe
- Comes with 7 sample recipes

## Tech stack

- .NET 10 / ASP.NET Core Web API (controllers)
- Entity Framework Core with SQLite
- Swagger UI
- xUnit unit tests with Moq
- xUnit integration tests with WebApplicationFactory
- GitHub Actions

## Running it

Requires .NET 10: [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/DanGusmanov/RecipeApi.git
cd RecipeApi
dotnet run --project src/RecipeApi
```

Open http://localhost:5261/swagger.

![Swagger UI showing all the endpoints](docs/swagger.png)

The database (`recipes.db`) gets created and seeded on the first run.

## Running the tests

```bash
dotnet test
```

- Unit tests for the managers, with the repositories mocked using Moq
- Unit tests for the repositories, run against a real in memory SQLite database
- Integration tests that start the whole API and send real HTTP requests
- Every test gets its own fresh database

## Endpoints

| Method | Endpoint | Description |
| ------ | -------- | ----------- |
| GET | `/api/recipes` | List recipes (search, filter, sort, page) |
| GET | `/api/recipes/{id}` | Get one recipe with ingredients and steps |
| POST | `/api/recipes` | Create a recipe with ingredients and steps |
| PUT | `/api/recipes/{id}` | Replace a recipe |
| DELETE | `/api/recipes/{id}` | Delete a recipe |
| GET | `/api/recipes/{recipeId}/steps` | List a recipe's steps |
| GET | `/api/recipes/{recipeId}/steps/{stepId}` | Get one step |
| POST | `/api/recipes/{recipeId}/steps` | Add a step to the end |
| PUT | `/api/recipes/{recipeId}/steps/{stepId}` | Update a step |
| DELETE | `/api/recipes/{recipeId}/steps/{stepId}` | Delete a step |
| GET | `/api/ingredients` | List all ingredients |
| GET | `/api/ingredients/{id}` | Get one ingredient |
| POST | `/api/ingredients` | Create an ingredient |

### Query options for `GET /api/recipes`

All optional.

| Parameter | Example | What it does |
| --------- | ------- | ------------ |
| `search` | pasta | Searches the title and description |
| `ingredient` | chicken | Recipes that use a matching ingredient |
| `difficulty` | Easy | Easy, Medium or Hard |
| `maxTime` | 30 | Total time (prep + cook) in minutes |
| `sortBy` | totalTime | title (default), totalTime or createdAt |
| `sortDir` | desc | asc (default) or desc |
| `page` | 2 | Page number, starts at 1 |
| `pageSize` | 20 | Results per page, 10 by default, max 50 |

## Examples

### Search and paging

`GET /api/recipes?maxTime=20&sortBy=totalTime&pageSize=2`

```json
{
  "items": [
    { "id": 7, "title": "Guacamole", "totalTimeMinutes": 10, "difficulty": "Easy" },
    { "id": 4, "title": "Greek Salad", "totalTimeMinutes": 15, "difficulty": "Easy" }
  ],
  "page": 1,
  "pageSize": 2,
  "totalCount": 3,
  "totalPages": 2
}
```

### Creating a recipe

`POST /api/recipes`

```json
{
  "title": "Guacamole",
  "description": "Simple avocado dip.",
  "prepTimeMinutes": 10,
  "cookTimeMinutes": 0,
  "servings": 4,
  "difficulty": "Easy",
  "ingredients": [
    { "name": "avocado", "quantity": 3, "unit": "whole" },
    { "name": "lime", "quantity": 1, "unit": "whole" }
  ],
  "steps": [
    "Mash the avocados in a bowl.",
    "Stir in the lime juice and season with salt."
  ]
}
```

Returns 201 Created with the new recipe and a Location header.

### Errors

All errors use the same [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) JSON format.

- 400 for bad input
- 404 when a recipe, step or ingredient doesn't exist
- 409 when adding an ingredient that already exists

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Title": ["The Title field is required."],
    "Servings": ["The field Servings must be between 1 and 100."]
  }
}
```

## Design decisions

### DTOs instead of the database models

- The API never returns the EF entities directly, it uses separate request and response records
- The database can change without breaking clients
- No circular references
- The list returns a short summary, the single recipe view returns everything

### Steps are nested under recipes

- A step doesn't mean anything without its recipe, so the routes are `/api/recipes/{recipeId}/steps`
- A step from a different recipe returns 404
- Deleting a step moves the later ones up so the numbering stays 1, 2, 3

### Ingredients are found or created by name

This one took the most thought.

- When creating a recipe you only send ingredient names
- The API reuses an ingredient if it already exists, and creates it if not
- Names are saved lowercase with a unique index, so "Garlic" and "garlic" are the same row
- All existing ingredients are looked up in one query, not one per ingredient
- The recipe, ingredients and steps are saved in one go, so it all goes in together or not at all

### Join table with quantity

- Recipes and ingredients are many-to-many
- The join table also stores the quantity and unit, because "200 g" is part of the recipe, not the ingredient

### Filters are query parameters

- Everything is an option on `GET /api/recipes` instead of separate routes, like `?ingredient=garlic&maxTime=30`
- Sorting falls back to the id when two recipes have the same value, otherwise paging can skip or repeat items

### Three layers

Each request goes controller → manager → repository.

- **Controllers** only handle HTTP, like reading the request and returning 200, 404 or 409
- **Managers** (BusinessLayer) hold the rules, like reusing ingredients and renumbering steps
- **Repositories** (DataLayer) are the only part that talks to the database
- Each layer gets the next one through dependency injection, set up in `Program.cs`
- This made unit testing easier, since a manager can be tested with a fake repository

### Validation

- Request records use attributes like `[Required]` and `[Range]`, and invalid requests get a 400 automatically
- For rules that need the whole request (like duplicate ingredients) I used `IValidatableObject`

## Project structure

```
src/RecipeApi/
  Controllers/      API endpoints
  BusinessLayer/    Managers with the app's rules
  DataLayer/        Repositories, AppDbContext and sample data
  Dtos/             Request and response records
  Migrations/       EF Core migrations
  Models/           Database entities
tests/RecipeApi.UnitTests/
  BusinessLayer/    Manager tests
  DataLayer/        Repository tests
tests/RecipeApi.Tests/
  Integration tests
```

## What I want to add next

- Searching by more than one ingredient, so you can ask "what can I make with chicken and rice?"
- Making sure a recipe always keeps at least one step. Right now you can delete all of them.

## How I built this

I used AI as an assistant throughout this project. It helped me plan the project, break features into manageable steps, and set up the initial project structure and layout.

I also used it to explore implementation options, troubleshoot, and work through C# and ASP.NET Core concepts that were new to me. I built the project incrementally, reviewing the code, testing endpoints through Swagger, and using unit and integration tests to verify the behavior.

My goal was to learn how the back end works and understand the code, architecture and decisions behind it, not just to get the API working.

The original step by step plan I followed is in [docs/development-plan.md](docs/development-plan.md). If you're new to ASP.NET Core and want to build something similar, it might help as a guide.
