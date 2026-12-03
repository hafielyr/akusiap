using Akusiap.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Akusiap.TestSupport.Database;

/// <summary>
/// A SQLite database file of its own in the temp folder, deleted on dispose (D-15, CF-01). No server is needed: the
/// app runs on SQLite, the engine behind Cloudflare D1.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    public const string NamePrefix = "akusiap_test_";

    private TestDatabase(string path)
    {
        Path = path;
        ConnectionString = new SqliteConnectionStringBuilder { DataSource = path, Pooling = true }.ToString();
    }

    public string Path { get; }

    public string ConnectionString { get; }

    /// <summary>Creates an empty database.</summary>
    public static async Task<TestDatabase> CreateAsync()
    {
        var database = new TestDatabase(System.IO.Path.Combine(System.IO.Path.GetTempPath(), NamePrefix + Guid.NewGuid().ToString("N") + ".db"));
        await using var db = database.CreateContext();
        await db.UseWriteAheadLogAsync(CancellationToken.None);
        return database;
    }

    /// <summary>Creates the database and applies all migrations; deletes it again if that fails.</summary>
    public static async Task<TestDatabase> CreateMigratedAsync()
    {
        var database = await CreateAsync();
        try
        {
            await using var db = database.CreateContext();
            await db.Database.MigrateAsync();
            return database;
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }

    public AppDbContext CreateContext() => new(Options().Options);

    /// <summary>The app's own context options (<see cref="AppDatabase"/>) for this file, to add interceptors to.</summary>
    public DbContextOptionsBuilder<AppDbContext> Options()
    {
        var builder = new DbContextOptionsBuilder<AppDbContext>();
        builder.UseAppDatabase(ConnectionString);
        return builder;
    }

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { Path, Path + "-wal", Path + "-shm" })
        {
            try
            {
                File.Delete(file);
            }
            catch (IOException)
            {
                // Still open somewhere; the temp folder is cleaned eventually.
            }
        }

        return ValueTask.CompletedTask;
    }
}
