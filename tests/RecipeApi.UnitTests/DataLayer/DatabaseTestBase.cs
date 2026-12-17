using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RecipeApi.DataLayer;

namespace RecipeApi.UnitTests.DataLayer;

// Repositories are tested against a real in memory sqlite db, since the queries are what we're testing
// xUnit makes a new instance per test, so every test starts with an empty db
public abstract class DatabaseTestBase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    protected readonly AppDbContext Db;

    protected DatabaseTestBase()
    {
        // in memory db is gone once the connection closes, so keep it open until the test is done
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Db = new AppDbContext(options);
        Db.Database.EnsureCreated();
    }

    // saves test data, then clears EF's memory so the repository has to load it from the db
    protected async Task AddDataAsync(params object[] entities)
    {
        Db.AddRange(entities);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
