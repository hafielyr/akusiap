using System.Data.Common;
using Akusiap.Infrastructure.Persistence.D1;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Akusiap.Infrastructure.Persistence;

/// <summary>
/// The database is SQLite, the engine behind Cloudflare D1 (CF-01, D-146): a local file in development and tests, and
/// D1 through the Worker's gateway in production (CF-02, D-148). Every context, in the app and in tests, is configured
/// here so they behave the same.
/// <list type="bullet">
/// <item><c>Data Source=App_Data/akusiap.db</c>: a SQLite file (a relative path is resolved against the content root).</item>
/// <item><c>D1 Gateway=http://d1.internal/</c>: Cloudflare D1, through the gateway the container's Worker provides.</item>
/// </list>
/// </summary>
public static class AppDatabase
{
    public const string D1GatewayKey = "D1 Gateway";

    /// <param name="createD1HttpClient">Gives the HTTP client for D1; required when the connection string names a gateway.</param>
    public static DbContextOptionsBuilder UseAppDatabase(
        this DbContextOptionsBuilder options, string connectionString, string? contentRoot = null, Func<HttpClient>? createD1HttpClient = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (D1Gateway(connectionString) is { } gateway)
        {
            var http = createD1HttpClient?.Invoke() ?? throw new InvalidOperationException("D1 needs an HTTP client for its gateway.");
            return options
                .UseSqlite(new D1Connection(new D1Client(http, gateway)), contextOwnsConnection: true, D1Rules)
                .UseSnakeCaseNamingConvention();
        }

        return options
            .UseSqlite(Resolve(connectionString, contentRoot), D1Rules)
            .UseSnakeCaseNamingConvention();
    }

    /// <summary>
    /// The same SQL for a file and for D1: one statement per command (D1 runs only the first), and a list in
    /// <c>ids.Contains(x)</c> sent as one JSON parameter (<c>json_each</c>) instead of one parameter per item, because D1
    /// takes at most 100 parameters per statement.
    /// </summary>
    private static void D1Rules(Microsoft.EntityFrameworkCore.Infrastructure.SqliteDbContextOptionsBuilder sqlite) => sqlite
        .MaxBatchSize(1)
        .UseParameterizedCollectionMode(ParameterTranslationMode.Parameter);

    /// <summary>The D1 gateway the connection string names, or null for a SQLite file.</summary>
    public static Uri? D1Gateway(string connectionString) =>
        Setting(connectionString, D1GatewayKey) is { } text ? new Uri(text, UriKind.Absolute) : null;

    private static string? Setting(string connectionString, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        var builder = new DbConnectionStringBuilder();
        try
        {
            builder.ConnectionString = connectionString;
        }
        catch (ArgumentException)
        {
            return null;
        }

        return builder.TryGetValue(key, out var value) && value is string { Length: > 0 } text ? text : null;
    }

    /// <summary>The connection string with an absolute file path; refuses the PostgreSQL strings used before CF-01.</summary>
    public static string Resolve(string connectionString, string? contentRoot = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        if (connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Default is a PostgreSQL connection string, but the app now uses SQLite (CF-01). " +
                "Remove it with: dotnet user-secrets remove \"ConnectionStrings:Default\" --project src/Akusiap.Web " +
                "(development then uses App_Data/akusiap.db), or set it to \"Data Source=<file>.db\".");
        }

        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (builder.DataSource is { Length: > 0 } source && source != ":memory:" && !source.StartsWith("file:", StringComparison.Ordinal))
        {
            var path = Path.IsPathRooted(source) ? source : Path.GetFullPath(Path.Combine(contentRoot ?? Directory.GetCurrentDirectory(), source));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            builder.DataSource = path;
        }

        return builder.ToString();
    }

    /// <summary>Whether this context talks to D1 (production) rather than a SQLite file.</summary>
    public static bool IsD1(this DbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        return db.Database.GetDbConnection() is D1Connection;
    }

    /// <summary>
    /// Turns on write-ahead logging for a SQLite file, so the app and a second process (tests, <c>load-cpns-pack</c>)
    /// can read while one writes. The setting is kept in the file. D1 manages its own storage, so nothing happens there.
    /// </summary>
    public static async Task UseWriteAheadLogAsync(this DbContext db, CancellationToken cancellationToken)
    {
        if (db.IsD1())
        {
            return;
        }

        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken).ConfigureAwait(false);
    }
}
