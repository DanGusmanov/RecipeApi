using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using RecipeApi.BusinessLayer;
using RecipeApi.DataLayer;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// strict numbers + enums as strings ("Easy" instead of 0)
// controllers and openapi use separate json options so set both
// strict to fix swagger ui not accepting the id param
builder.Services.AddControllers(options =>
    {
        // stops the extra "The request field is required." error when the json is bad,
        // every dto already marks its required fields with [Required]
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    });
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
});

builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// controller -> manager -> repository, each one gets the next passed in
builder.Services.AddScoped<IIngredientsManager, IngredientsManager>();
builder.Services.AddScoped<IIngredientRepository, IngredientRepository>();
builder.Services.AddScoped<IStepsManager, StepsManager>();
builder.Services.AddScoped<IStepRepository, StepRepository>();
builder.Services.AddScoped<IRecipesManager, RecipesManager>();
builder.Services.AddScoped<IRecipeRepository, RecipeRepository>();

// every error comes back as the same json shape (ProblemDetails) instead of html or an empty body
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "Recipe API v1"));

    // Apply migrations and add sample recipes when running locally
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    DbSeeder.Seed(db);
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// So the test project can use Program
public partial class Program { }
