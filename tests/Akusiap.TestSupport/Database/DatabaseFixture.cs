using Akusiap.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Akusiap.TestSupport.Database;

/// <summary>
/// One migrated database per test run (D-15, CF-01), shared through an xUnit collection fixture: a SQLite file, or a
/// local Cloudflare D1 when <see cref="D1GatewayVariable"/> is set (CF-02; <c>tools/d1-test.sh</c> starts one).
/// Tests sharing it must only rely on rows they created themselves (use <see cref="Builders.TestData"/>, which makes
/// every name unique). Tests that need an empty database or change whole tables use <see cref="TestDatabase"/> directly.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    /// <summary>The local D1 gateway to test against, for example <c>http://127.0.0.1:8799/d1/</c> (already migrated).</summary>
    public const string D1GatewayVariable = "AKUSIAP_TEST_D1";

    private static readonly HttpClient D1Http = new();

    private TestDatabase? _file;
    private string? _connectionString;

    public string ConnectionString => _connectionString ?? throw new InvalidOperationException("The fixture is not initialized.");

    /// <summary>Whether this run uses D1 instead of a SQLite file.</summary>
    public bool IsD1 { get; private set; }

    public async Task InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable(D1GatewayVariable) is { Length: > 0 } gateway)
        {
            IsD1 = true;
            _connectionString = $"{AppDatabase.D1GatewayKey}={gateway}";
            return;
        }

        _file = await TestDatabase.CreateMigratedAsync();
        _connectionString = _file.ConnectionString;
    }

    public async Task DisposeAsync()
    {
        if (_file is not null)
        {
            await _file.DisposeAsync();
        }
    }

    public AppDbContext CreateContext() => new(Options().Options);

    /// <summary>The app's context options for this database, to add interceptors to.</summary>
    public DbContextOptionsBuilder<AppDbContext> Options()
    {
        var builder = new DbContextOptionsBuilder<AppDbContext>();
        builder.UseAppDatabase(ConnectionString, createD1HttpClient: () => D1Http);
        return builder;
    }
}
