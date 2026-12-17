# Recipe API: Development Plan

> This is the plan I made with AI at the start of the project and followed as a guide. The finished code is different in a few places (for example it uses only the Swagger UI package, newer GitHub Actions versions, and some commits were combined). Use it as a rough guide, not an exact match for the code. I removed a few personal notes about job applications.

A RESTful C# Web API built with ASP.NET Core, EF Core and SQLite, including tests, continuous integration and documentation.
Each phase lists the commits to make along the way.

> Tip: In VS Code press `Cmd + Shift + V` to view this file formatted. Tick the checkboxes as you go.

---

## Table of Contents

- [Phase 0: One-time setup (Mac)](#phase-0-one-time-setup-mac)
- [Phase 1: Create the project and repo](#phase-1-create-the-project-and-repo)
- [Phase 2: Clean up the template and add Swagger UI](#phase-2-clean-up-the-template-and-add-swagger-ui)
- [Phase 3: Data models and database](#phase-3-data-models-and-database)
- [Phase 4: Seed data](#phase-4-seed-data)
- [Phase 5: Ingredients endpoints](#phase-5-ingredients-endpoints-start-simple)
- [Phase 6: Recipes CRUD](#phase-6-recipes-crud-the-core)
- [Phase 7: Nested Steps endpoints](#phase-7-nested-steps-endpoints)
- [Phase 8: Filtering, sorting, paging, and error handling](#phase-8-filtering-sorting-paging-and-error-handling)
- [Phase 9: Tests](#phase-9-tests)
- [Phase 10: Continuous integration](#phase-10-continuous-integration)
- [Phase 11: README and polish](#phase-11-readme-and-polish)
- [Final API reference](#final-api-reference)

---

## Phase 0: One-time setup (Mac)

### Install these

- [ ] **.NET 10 SDK** (the current long-term support version) from https://dotnet.microsoft.com/download
  ```bash
  dotnet --version   # should print 10.x.x
  ```
- [ ] **VS Code** with the **C# Dev Kit** extension. Visual Studio isn't available on Mac anymore, so use VS Code or JetBrains Rider.
- [ ] **Git**. Run `git --version`; macOS will offer to install it if it's missing.
- [ ] **A GitHub account**
- [ ] **The EF Core command-line tool**
  ```bash
  dotnet tool install --global dotnet-ef
  ```
- [ ] Optional: **DB Browser for SQLite**, to look inside your database file

### Set up Git once

```bash
git config --global user.name "Your Name"
git config --global user.email "the-email-on-your-github-account"
```

---

## Phase 1: Create the project and repo

```bash
mkdir RecipeApi && cd RecipeApi
git init
dotnet new gitignore
dotnet new sln -n RecipeApi
dotnet new webapi -n RecipeApi -o src/RecipeApi --use-controllers
dotnet sln add src/RecipeApi
```

Create a `README.md` with just a title and one sentence for now.

- [ ] **Commit:** `chore: initial ASP.NET Core Web API project setup`

Create an **empty** repo on GitHub (no README or .gitignore), then:

```bash
git remote add origin https://github.com/<your-username>/RecipeApi.git
git branch -M main
git push -u origin main
```

### Final folder layout

```
RecipeApi/
├── RecipeApi.sln
├── README.md
├── .gitignore
├── .github/workflows/ci.yml      ← Phase 10
├── src/
│   └── RecipeApi/
│       ├── Controllers/
│       ├── Data/
│       ├── Dtos/
│       ├── Models/
│       ├── Services/
│       ├── Migrations/
│       └── Program.cs
└── tests/
    └── RecipeApi.Tests/          ← Phase 9
```

---

## Phase 2: Clean up the template and add Swagger UI

1. Delete `WeatherForecast.cs` and `Controllers/WeatherForecastController.cs`.
2. Since .NET 9, the template creates an OpenAPI document but no UI to browse it, so add one:
   ```bash
   cd src/RecipeApi
   dotnet add package Swashbuckle.AspNetCore
   ```
3. In `Program.cs`, inside `if (app.Environment.IsDevelopment())`:
   ```csharp
   app.MapOpenApi();
   app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "Recipe API v1"));
   ```
4. Run `dotnet run` and open `http://localhost:<port>/swagger`. The port is printed in the terminal.

- [ ] **Commit:** `chore: remove weather forecast template code`
- [ ] **Commit:** `feat: add Swagger UI for API documentation`

---

## Phase 3: Data models and database

```bash
dotnet add package Microsoft.EntityFrameworkCore.Sqlite
dotnet add package Microsoft.EntityFrameworkCore.Design
```

### Database diagram

```
Recipes 1 ──── * Steps
Recipes 1 ──── * RecipeIngredients * ──── 1 Ingredients
                 (Quantity, Unit)
```

### `Models/Recipe.cs`

```csharp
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
```

### `Models/Ingredient.cs`

```csharp
namespace RecipeApi.Models;

public class Ingredient
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<RecipeIngredient> RecipeIngredients { get; set; } = new();
}
```

### `Models/RecipeIngredient.cs` (join table with extra data)

```csharp
namespace RecipeApi.Models;

public class RecipeIngredient
{
    public int RecipeId { get; set; }
    public Recipe Recipe { get; set; } = null!;

    public int IngredientId { get; set; }
    public Ingredient Ingredient { get; set; } = null!;

    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "";
}
```

### `Models/Step.cs`

```csharp
namespace RecipeApi.Models;

public class Step
{
    public int Id { get; set; }
    public int RecipeId { get; set; }
    public int StepNumber { get; set; }
    public string Instruction { get; set; } = "";
}
```

### `Data/AppDbContext.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using RecipeApi.Models;

namespace RecipeApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<Step> Steps => Set<Step>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Composite primary key for the many-to-many join table
        b.Entity<RecipeIngredient>().HasKey(ri => new { ri.RecipeId, ri.IngredientId });

        // Ingredient names must be unique ("flour" only exists once)
        b.Entity<Ingredient>().HasIndex(i => i.Name).IsUnique();

        // Store the enum as readable text ("Easy") instead of a number
        b.Entity<Recipe>().Property(r => r.Difficulty).HasConversion<string>();
    }
}
```

### Register it

`appsettings.json`:

```json
"ConnectionStrings": {
  "Default": "Data Source=recipes.db"
}
```

`Program.cs`:

```csharp
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
```

### Create the database

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Add these lines to `.gitignore`, so the database file itself is never committed:

```
*.db
*.db-shm
*.db-wal
```

- [ ] **Commit:** `feat: add Recipe, Ingredient, RecipeIngredient, and Step models`
- [ ] **Commit:** `feat: configure AppDbContext with SQLite and many-to-many mapping`
- [ ] **Commit:** `feat: add initial EF Core migration`

---

## Phase 4: Seed data

Write `Data/DbSeeder.cs` with a static method that adds 5 to 8 real recipes (with ingredients and steps) **only if the database is empty**. Call it on startup in Development:

```csharp
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    DbSeeder.Seed(db);
}
```

- [ ] **Commit:** `feat: seed database with sample recipes`

---

## Phase 5: Ingredients endpoints (start simple)

Build the simplest resource first, to learn the pattern.

### `Dtos/IngredientDtos.cs`

```csharp
using System.ComponentModel.DataAnnotations;

namespace RecipeApi.Dtos;

public record IngredientResponse(int Id, string Name);

public record CreateIngredientRequest(
    [Required, MaxLength(100)] string Name);
```

### `Controllers/IngredientsController.cs`

| Method | Route                   | Success                                   | Errors                                         |
| ------ | ----------------------- | ----------------------------------------- | ---------------------------------------------- |
| GET    | `/api/ingredients`      | 200                                       |                                                |
| GET    | `/api/ingredients/{id}` | 200                                       | 404                                            |
| POST   | `/api/ingredients`      | 201 + Location header (`CreatedAtAction`) | 400 if invalid, 409 if the name already exists |

Rules to follow:

- Put `[ApiController]` and `[Route("api/[controller]")]` on the controller.
- Make every action `async` and use `ToListAsync()`, `FindAsync()` and so on.
- Return DTOs, never the EF entities.

- [ ] **Commit:** `feat: add ingredient DTOs`
- [ ] **Commit:** `feat: add Ingredients controller with GET and POST endpoints`

---

## Phase 6: Recipes CRUD (the core)

### 1. DTOs: `Dtos/RecipeDtos.cs`

```csharp
using System.ComponentModel.DataAnnotations;
using RecipeApi.Models;

namespace RecipeApi.Dtos;

public record RecipeIngredientRequest(
    [Required, MaxLength(100)] string Name,
    [Range(0.01, 10000)] decimal Quantity,
    [Required, MaxLength(30)] string Unit);

public record CreateRecipeRequest(
    [Required, MaxLength(200)] string Title,
    string? Description,
    [Range(0, 1440)] int PrepTimeMinutes,
    [Range(0, 1440)] int CookTimeMinutes,
    [Range(1, 100)] int Servings,
    Difficulty Difficulty,
    List<RecipeIngredientRequest> Ingredients,
    List<string> Steps);

public record RecipeSummaryResponse(
    int Id, string Title, int TotalTimeMinutes, string Difficulty);

public record RecipeIngredientResponse(string Name, decimal Quantity, string Unit);
public record StepResponse(int Id, int StepNumber, string Instruction);

public record RecipeDetailResponse(
    int Id, string Title, string? Description,
    int PrepTimeMinutes, int CookTimeMinutes, int Servings,
    string Difficulty, DateTime CreatedAt,
    List<RecipeIngredientResponse> Ingredients,
    List<StepResponse> Steps);
```

So that clients can send `"difficulty": "Easy"` as text instead of a number, add this in `Program.cs`:

```csharp
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters
        .Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
```

### 2. Service layer

- `Services/IRecipeService.cs`: the interface
- `Services/RecipeService.cs`: the logic, which uses `AppDbContext`
- Register it in `Program.cs`: `builder.Services.AddScoped<IRecipeService, RecipeService>();`
- The controller only calls the service and decides the HTTP response. That keeps controllers thin.

### 3. Endpoints: `Controllers/RecipesController.cs`

| Method | Route               | Success                  | Errors   |
| ------ | ------------------- | ------------------------ | -------- |
| GET    | `/api/recipes`      | 200, a list of summaries |          |
| GET    | `/api/recipes/{id}` | 200 with full detail     | 404      |
| POST   | `/api/recipes`      | 201 + Location header    | 400      |
| PUT    | `/api/recipes/{id}` | 204                      | 400, 404 |
| DELETE | `/api/recipes/{id}` | 204                      | 404      |

For full detail, load related data with:

```csharp
_db.Recipes
   .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
   .Include(r => r.Steps)
   .FirstOrDefaultAsync(r => r.Id == id);
```

### The tricky part

**Nested create.** When a client POSTs a recipe that includes ingredients:

1. Normalize each ingredient name (trim it and make it lowercase).
2. Look it up in `Ingredients`. If it doesn't exist, create it.
3. Create a `RecipeIngredient` linking the recipe and the ingredient, with the quantity and unit.
4. Number the steps 1, 2, 3, and so on.
5. Save everything in a single `SaveChangesAsync()` call, so it all succeeds or all fails together.

- [ ] **Commit:** `feat: add recipe request/response DTOs`
- [ ] **Commit:** `feat: add RecipeService with get-all and get-by-id`
- [ ] **Commit:** `feat: add Recipes controller GET endpoints`
- [ ] **Commit:** `feat: add POST /api/recipes with nested ingredient creation`
- [ ] **Commit:** `feat: add PUT and DELETE for recipes`

---

## Phase 7: Nested Steps endpoints

| Method | Route                                    | Success | Errors               |
| ------ | ---------------------------------------- | ------- | -------------------- |
| GET    | `/api/recipes/{recipeId}/steps`          | 200     | 404 recipe not found |
| POST   | `/api/recipes/{recipeId}/steps`          | 201     | 400, 404             |
| PUT    | `/api/recipes/{recipeId}/steps/{stepId}` | 204     | 400, 404             |
| DELETE | `/api/recipes/{recipeId}/steps/{stepId}` | 204     | 404                  |

Return 404 if the step exists but belongs to a **different** recipe.

- [ ] **Commit:** `feat: add nested steps endpoints under recipes`

---

## Phase 8: Filtering, sorting, paging, and error handling

### Query parameters on `GET /api/recipes`

| Parameter          | Example                                     | Effect                                 |
| ------------------ | ------------------------------------------- | -------------------------------------- |
| `search`           | `?search=pasta`                             | Title or description contains the text |
| `ingredient`       | `?ingredient=chicken`                       | The recipe uses this ingredient        |
| `difficulty`       | `?difficulty=Easy`                          | Exact match                            |
| `maxTime`          | `?maxTime=30`                               | Prep + cook time is 30 minutes or less |
| `sortBy`           | `?sortBy=title` / `totalTime` / `createdAt` | Sort field                             |
| `sortDir`          | `?sortDir=asc` / `desc`                     | Sort direction                         |
| `page`, `pageSize` | `?page=2&pageSize=10`                       | Paging (cap `pageSize` at 50)          |

### How to build it

- Create a `Dtos/RecipeQueryParameters.cs` class and bind it with `[FromQuery]`.
- Start with `IQueryable<Recipe> query = _db.Recipes;` and add `.Where(...)` only for the filters that were provided.
- Count the total, then apply `.Skip((page - 1) * pageSize).Take(pageSize)`.
- Return a paged wrapper:

```csharp
public record PagedResponse<T>(
    List<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);
```

### Consistent errors

In `Program.cs`:

```csharp
builder.Services.AddProblemDetails();
// ...
app.UseExceptionHandler();
app.UseStatusCodePages();
```

Every error now returns standard JSON (RFC 7807 ProblemDetails) instead of an HTML page or a stack trace.

- [ ] **Commit:** `feat: add search and filtering to GET /api/recipes`
- [ ] **Commit:** `feat: add sorting and pagination`
- [ ] **Commit:** `feat: add global error handling with ProblemDetails`

---

## Phase 9: Tests

From the repo root:

```bash
dotnet new xunit -n RecipeApi.Tests -o tests/RecipeApi.Tests
dotnet sln add tests/RecipeApi.Tests
dotnet add tests/RecipeApi.Tests reference src/RecipeApi
dotnet add tests/RecipeApi.Tests package Microsoft.AspNetCore.Mvc.Testing
dotnet add tests/RecipeApi.Tests package Microsoft.EntityFrameworkCore.Sqlite
```

Add this line at the very bottom of `Program.cs`, so the test project can access it:

```csharp
public partial class Program { }
```

### Setup

- Create a `CustomWebApplicationFactory : WebApplicationFactory<Program>`.
- In it, replace the real `AppDbContext` registration with an **in-memory SQLite** connection (`"DataSource=:memory:"`, kept open for the duration of the test).
- Use `factory.CreateClient()` to send real HTTP requests to your API.

### Tests to write (aim for 8 to 12)

- [ ] `GET /api/recipes` returns 200
- [ ] `GET /api/recipes/{missingId}` returns 404
- [ ] `POST` a valid recipe returns 201 with a `Location` header
- [ ] `POST` an invalid recipe (empty title) returns 400
- [ ] `POST` with a new ingredient name creates that ingredient
- [ ] `POST` with an existing ingredient name reuses it (no duplicate)
- [ ] `PUT` updates the recipe and returns 204
- [ ] `PUT` a missing id returns 404
- [ ] `DELETE` returns 204, and a `GET` afterwards returns 404
- [ ] `?maxTime=30` returns only matching recipes
- [ ] Paging returns the correct `totalCount` and `totalPages`

Run them with:

```bash
dotnet test
```

- [ ] **Commit:** `test: add integration test project with WebApplicationFactory`
- [ ] **Commit:** `test: add recipe CRUD integration tests`
- [ ] **Commit:** `test: add filtering and pagination tests`

---

## Phase 10: Continuous integration

Create `.github/workflows/ci.yml`:

```yaml
name: CI

on: [push, pull_request]

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: "10.0.x"
      - run: dotnet restore
      - run: dotnet build --no-restore
      - run: dotnet test --no-build
```

Every push will now show a green checkmark on GitHub.

- [ ] **Commit:** `ci: add GitHub Actions workflow to build and test`

---

## Phase 11: README and polish

The README is the first thing people will read, so include:

1. **What it is:** one paragraph.
2. **Tech stack:** .NET 10, ASP.NET Core, EF Core, SQLite, xUnit, GitHub Actions.
3. **How to run it:**
   ```bash
   git clone https://github.com/<your-username>/RecipeApi.git
   cd RecipeApi
   dotnet run --project src/RecipeApi
   # open http://localhost:<port>/swagger
   ```
4. **How to test it:** `dotnet test`
5. **Endpoint table:** copy it from the [Final API reference](#final-api-reference) below.
6. **Example request and response**, e.g. a full `POST /api/recipes` body and what comes back.
7. **Design decisions.** This section matters most:
   - Why DTOs instead of returning entities
   - Why steps are nested under recipes (`/api/recipes/{id}/steps`)
   - How ingredients are found or created by name, and why ingredient names are unique
   - Why filters are query parameters instead of separate routes
   - Which status codes you chose, and why
8. **What I'd add next:** authentication (JWT), caching, user ratings, Docker.
9. **A screenshot of Swagger UI.**

- [ ] **Commit:** `docs: write README with setup, endpoints, and design decisions`
- [ ] **Commit:** `docs: add Swagger screenshot`

---

## Final API reference

### Recipes

| Method | Endpoint            | Description                              | Success |
| ------ | ------------------- | ---------------------------------------- | ------- |
| GET    | `/api/recipes`      | List recipes (filter, sort, page)        | 200     |
| GET    | `/api/recipes/{id}` | Get full recipe                          | 200     |
| POST   | `/api/recipes`      | Create recipe with ingredients and steps | 201     |
| PUT    | `/api/recipes/{id}` | Replace recipe                           | 204     |
| DELETE | `/api/recipes/{id}` | Delete recipe                            | 204     |

### Steps (nested)

| Method | Endpoint                                 | Description | Success |
| ------ | ---------------------------------------- | ----------- | ------- |
| GET    | `/api/recipes/{recipeId}/steps`          | List steps  | 200     |
| POST   | `/api/recipes/{recipeId}/steps`          | Add step    | 201     |
| PUT    | `/api/recipes/{recipeId}/steps/{stepId}` | Update step | 204     |
| DELETE | `/api/recipes/{recipeId}/steps/{stepId}` | Delete step | 204     |

### Ingredients

| Method | Endpoint                | Description       | Success |
| ------ | ----------------------- | ----------------- | ------- |
| GET    | `/api/ingredients`      | List ingredients  | 200     |
| GET    | `/api/ingredients/{id}` | Get ingredient    | 200     |
| POST   | `/api/ingredients`      | Create ingredient | 201     |

### Status codes used

| Code | Meaning      | When                                          |
| ---- | ------------ | --------------------------------------------- |
| 200  | OK           | Successful GET                                |
| 201  | Created      | Successful POST (with `Location` header)      |
| 204  | No Content   | Successful PUT or DELETE                      |
| 400  | Bad Request  | Validation failed                             |
| 404  | Not Found    | The resource doesn't exist                    |
| 409  | Conflict     | Duplicate ingredient name                     |
| 500  | Server Error | Unexpected error (returned as ProblemDetails) |

### Example: `POST /api/recipes`

Request body:

```json
{
  "title": "Garlic Butter Pasta",
  "description": "Quick weeknight pasta.",
  "prepTimeMinutes": 5,
  "cookTimeMinutes": 15,
  "servings": 2,
  "difficulty": "Easy",
  "ingredients": [
    { "name": "spaghetti", "quantity": 200, "unit": "g" },
    { "name": "butter", "quantity": 3, "unit": "tbsp" },
    { "name": "garlic", "quantity": 4, "unit": "cloves" }
  ],
  "steps": [
    "Boil the pasta in salted water.",
    "Melt butter and sauté minced garlic for 2 minutes.",
    "Toss pasta with garlic butter and serve."
  ]
}
```

Response: `201 Created`, with `Location: /api/recipes/9` and the full recipe in the body.
