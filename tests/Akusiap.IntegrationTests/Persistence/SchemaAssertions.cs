using System.Text.RegularExpressions;
using Akusiap.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Akusiap.IntegrationTests.Persistence;

/// <summary>
/// Compares a migrated database with schema.sql. The database is SQLite (CF-01, D-146), so schema.sql's PostgreSQL
/// types are compared by the SQLite storage type they map to, and constraint names are read from SQLite's errors.
/// </summary>
internal static partial class SchemaAssertions
{
    /// <summary>
    /// Expected columns per table as "column type", with "?" for nullable and PostgreSQL udt names
    /// (int8, text, timestamptz …). Returns one line per missing or different column.
    /// </summary>
    public static async Task<List<string>> FindColumnProblemsAsync(AppDbContext db, IReadOnlyDictionary<string, string[]> expected)
    {
        var problems = new List<string>();
        foreach (var (table, specs) in expected)
        {
            var actual = await db.Database
                .SqlQueryRaw<ColumnInfo>("SELECT name AS \"Column\", type AS \"Type\", \"notnull\" = 0 AS \"Nullable\" FROM pragma_table_info({0})", table)
                .ToListAsync();
            var columns = actual.ToDictionary(c => c.Column);
            foreach (var spec in specs)
            {
                var parts = spec.Split(' ');
                var nullable = parts[1].EndsWith('?');
                var type = SqliteType(parts[1].TrimEnd('?'));
                if (!columns.TryGetValue(parts[0], out var column))
                {
                    problems.Add($"{table}.{parts[0]} is missing");
                }
                else if (!string.Equals(column.Type, type, StringComparison.OrdinalIgnoreCase) || column.Nullable != nullable)
                {
                    problems.Add($"{table}.{parts[0]} is {column.Type}{(column.Nullable ? "?" : "")}, expected {type}{(nullable ? "?" : "")} ({parts[1]})");
                }
            }
        }

        return problems;
    }

    /// <summary>
    /// True when <paramref name="table"/> has a unique index over exactly <paramref name="columns"/> ("a, b" or an
    /// expression such as "lower(email)"). Quotes are ignored.
    /// </summary>
    public static async Task<bool> HasUniqueIndexAsync(AppDbContext db, string table, string columns)
    {
        columns = columns.Replace("\"", string.Empty, StringComparison.Ordinal);
        var indexes = await UniqueIndexesAsync(db, table);
        return indexes.Any(i => i.Columns == columns) || await PrimaryKeyAsync(db, table) == columns;
    }

    /// <summary>
    /// Runs each statement and returns a line for every one that was accepted, or rejected by a different constraint.
    /// A failed statement changes nothing, so the cases don't affect each other. <c>now()</c> and
    /// <c>gen_random_uuid()</c> are written the SQLite way first.
    /// </summary>
    public static async Task<List<string>> FindUnenforcedRulesAsync(AppDbContext db, IEnumerable<(string Sql, string Constraint)> cases)
    {
        var problems = new List<string>();
        foreach (var (sql, constraint) in cases)
        {
            var sqlite = sql
                .Replace("now()", "strftime('%Y-%m-%d %H:%M:%f', 'now')", StringComparison.Ordinal)
                .Replace("gen_random_uuid()", "upper(hex(randomblob(16)))", StringComparison.Ordinal);
            try
            {
                await db.Database.ExecuteSqlRawAsync(sqlite);
                problems.Add($"accepted: {sql}");
            }
            catch (SqliteException ex)
            {
                // SQLite doesn't name the foreign key that failed, only that one did.
                var broken = await ConstraintOfAsync(db, ex.Message);
                if (broken != constraint && !(broken == "foreign key" && constraint.StartsWith("fk_", StringComparison.Ordinal)))
                {
                    problems.Add($"{sql} broke {broken}, expected {constraint}");
                }
            }
        }

        return problems;
    }

    /// <summary>The foreign keys of <paramref name="table"/> as "column -> table(column)".</summary>
    public static Task<List<string>> ForeignKeysAsync(AppDbContext db, string table) =>
        db.Database.SqlQueryRaw<string>("SELECT \"from\" || ' -> ' || \"table\" || '(' || \"to\" || ')' AS \"Value\" FROM pragma_foreign_key_list({0})", table).ToListAsync();

    /// <summary>SQLite names CHECK constraints and expression indexes in its errors; a plain unique index is named by its columns.</summary>
    private static async Task<string> ConstraintOfAsync(AppDbContext db, string message)
    {
        if (CheckPattern().Match(message) is { Success: true } check)
        {
            return check.Groups[1].Value;
        }

        if (IndexPattern().Match(message) is { Success: true } index)
        {
            return index.Groups[1].Value;
        }

        if (UniquePattern().Match(message) is { Success: true } unique)
        {
            var columns = unique.Groups[1].Value.Split(", ").Select(c => c.Split('.')).ToList();
            var table = columns[0][0];
            var list = string.Join(", ", columns.Select(c => c[1]));
            var indexes = await UniqueIndexesAsync(db, table);
            var match = indexes.Find(i => i.Columns == list).Name;
            return match ?? (await PrimaryKeyAsync(db, table) == list ? $"pk_{table}" : $"unique {table}({list})");
        }

        return message.Contains("FOREIGN KEY", StringComparison.Ordinal) ? "foreign key" : message;
    }

    private static async Task<List<(string Name, string Columns)>> UniqueIndexesAsync(AppDbContext db, string table)
    {
        var rows = await db.Database
            .SqlQueryRaw<IndexInfo>("SELECT name AS \"Name\", sql AS \"Sql\" FROM sqlite_master WHERE type = 'index' AND tbl_name = {0} AND sql LIKE 'CREATE UNIQUE%'", table)
            .ToListAsync();
        return [.. rows.Select(r => (r.Name, IndexedColumns(r.Sql.Replace("\"", string.Empty, StringComparison.Ordinal))))];
    }

    /// <summary>What is inside the parentheses after <c>ON table</c>, keeping nested ones: "lower(email)".</summary>
    private static string IndexedColumns(string createIndex)
    {
        var start = OnTablePattern().Match(createIndex) is { Success: true } on ? on.Index + on.Length : -1;
        if (start < 0)
        {
            return string.Empty;
        }

        var depth = 1;
        for (var i = start; i < createIndex.Length; i++)
        {
            depth += createIndex[i] switch { '(' => 1, ')' => -1, _ => 0 };
            if (depth == 0)
            {
                return createIndex[start..i];
            }
        }

        return string.Empty;
    }

    private static async Task<string> PrimaryKeyAsync(AppDbContext db, string table)
    {
        var keys = await db.Database
            .SqlQueryRaw<string>("SELECT name AS \"Value\" FROM pragma_table_info({0}) WHERE pk > 0 ORDER BY pk", table)
            .ToListAsync();
        return string.Join(", ", keys);
    }

    private static string SqliteType(string postgres) => postgres switch
    {
        "int8" or "int4" or "int2" or "bool" => "INTEGER",
        "numeric" or "float8" or "float4" => "REAL",
        "bytea" => "BLOB",
        _ => "TEXT", // text, varchar, uuid, timestamptz, date, jsonb
    };

    [GeneratedRegex("CHECK constraint failed: (\\w+)")]
    private static partial Regex CheckPattern();

    [GeneratedRegex("UNIQUE constraint failed: index '(\\w+)'")]
    private static partial Regex IndexPattern();

    [GeneratedRegex("UNIQUE constraint failed: ([\\w.]+(?:, [\\w.]+)*)")]
    private static partial Regex UniquePattern();

    [GeneratedRegex("ON \\w+ \\(")]
    private static partial Regex OnTablePattern();

    private sealed record ColumnInfo(string Column, string Type, bool Nullable);

    private sealed record IndexInfo(string Name, string Sql);
}
