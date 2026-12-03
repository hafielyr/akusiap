using Akusiap.Infrastructure.Persistence.D1;
using Microsoft.Data.Sqlite;

namespace Akusiap.IntegrationTests.Persistence;

/// <summary>CF-02 (D-148): how EF Core's SQL and values are prepared for D1. No database needed.</summary>
public sealed class D1SqlTests
{
    private static SqliteCommand Command(params (string Name, object? Value)[] parameters)
    {
        var command = new SqliteCommand();
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        return command;
    }

    [Fact]
    public void Named_parameters_become_numbered_in_collection_order_wherever_they_appear()
    {
        using var command = Command(("@p0", 1L), ("@__term_1", "x"), ("@p2", 3L));

        var statement = D1Sql.Bind("SELECT * FROM t WHERE b = @__term_1 AND a = @p0 OR a = @p0 LIMIT @p2", command.Parameters);

        Assert.Equal("SELECT * FROM t WHERE b = ?2 AND a = ?1 OR a = ?1 LIMIT ?3", statement.Sql);
        Assert.Equal(new object?[] { 1L, "x", 3L }, statement.Params);
    }

    [Fact]
    public void Quoted_text_and_comments_are_left_alone()
    {
        using var command = Command(("@p0", "2026-12-04 10:00:00"));
        const string sql = """
            SELECT "@p0", '@p0 it''s', [@p0] -- @p0
            FROM attempts /* @p0 */ WHERE json_extract(rules_snapshot, '$.timeLimitMinutes') > 0 AND started_at < datetime(@p0)
            """;

        var statement = D1Sql.Bind(sql, command.Parameters);

        Assert.Equal(sql.Replace("datetime(@p0)", "datetime(?1)", StringComparison.Ordinal), statement.Sql);
    }

    [Fact]
    public void One_statement_per_command_with_an_optional_trailing_semicolon()
    {
        using var command = Command();

        Assert.Equal("DELETE FROM t;\n", D1Sql.Bind("DELETE FROM t;\n", command.Parameters).Sql);
        Assert.Throws<D1Exception>(() => D1Sql.Bind("DELETE FROM t; DELETE FROM u;", command.Parameters));
        Assert.Equal("SELECT ';' ", D1Sql.Bind("SELECT ';' ", command.Parameters).Sql);
    }

    [Theory]
    [InlineData("SELECT 1", D1StatementKind.Read)]
    [InlineData("  with x as (select 1) select * from x", D1StatementKind.Read)]
    [InlineData("INSERT INTO \"subjects\" (\"id\", \"name\") VALUES (@p0, @p1);", D1StatementKind.Write)]
    [InlineData("UPDATE \"subjects\" SET \"name\" = @p0\nWHERE \"id\" = @p1\nRETURNING 1;", D1StatementKind.WriteReturningOne)]
    [InlineData("DELETE FROM \"subjects\"\nWHERE \"id\" = @p0\nRETURNING 1;", D1StatementKind.WriteReturningOne)]
    [InlineData("INSERT INTO \"plans\" (\"code\") VALUES (@p0)\nRETURNING \"id\";", D1StatementKind.WriteReturningValues)]
    public void Statements_are_classified_for_transactions(string sql, D1StatementKind expected) =>
        Assert.Equal(expected, D1Sql.Classify(sql));

    [Fact]
    public void Values_are_bound_as_Microsoft_Data_Sqlite_binds_them()
    {
        var id = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");
        using var command = Command(
            ("@a", true), ("@b", id), ("@c", new DateTime(2026, 12, 4, 1, 2, 3, 500, DateTimeKind.Utc)), ("@d", 2.5d), ("@e", null), ("@f", D1Values.MaxSafeInteger));

        var statement = D1Sql.Bind("SELECT @a, @b, @c, @d, @e, @f", command.Parameters);

        Assert.Equal(new object?[] { 1L, "0F8FAD5B-D9CB-469F-A165-70867728950E", "2026-12-04 01:02:03.5", 2.5d, null, D1Values.MaxSafeInteger }, statement.Params);
    }

    [Fact]
    public void Integers_beyond_2_53_keep_every_digit_as_text_and_values_that_would_change_are_refused()
    {
        using var large = Command(("@p0", long.MaxValue));
        using var notANumber = Command(("@p0", double.NaN));
        using var binary = Command(("@p0", new byte[] { 1 }));

        Assert.Equal(["9223372036854775807"], D1Sql.Bind("SELECT @p0", large.Parameters).Params);
        Assert.Throws<D1Exception>(() => D1Sql.Bind("SELECT @p0", notANumber.Parameters));
        Assert.Throws<D1Exception>(() => D1Sql.Bind("SELECT @p0", binary.Parameters));
    }

    [Theory]
    [InlineData("SAVEPOINT \"__EFSavePoint\";", D1SavepointAction.Create)]
    [InlineData("RELEASE SAVEPOINT \"__EFSavePoint\";", D1SavepointAction.Release)]
    [InlineData("release __EFSavePoint", D1SavepointAction.Release)]
    [InlineData("ROLLBACK TO SAVEPOINT \"__EFSavePoint\";", D1SavepointAction.RollbackTo)]
    [InlineData("ROLLBACK TRANSACTION TO __EFSavePoint", D1SavepointAction.RollbackTo)]
    public void Savepoint_statements_are_recognised(string sql, D1SavepointAction expected)
    {
        Assert.Equal((expected, "__EFSavePoint"), D1Sql.Savepoint(sql));
        Assert.Null(D1Sql.Savepoint("SELECT 'SAVEPOINT x'"));
    }
}
