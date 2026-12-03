using System.Data.Common;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Akusiap.Infrastructure.Persistence.D1;

/// <summary>What a statement does, which decides how it runs inside a D1 transaction.</summary>
public enum D1StatementKind
{
    /// <summary>SELECT and friends: always run at once, and see only committed rows.</summary>
    Read,

    /// <summary>INSERT, UPDATE, DELETE without RETURNING: buffered until commit.</summary>
    Write,

    /// <summary>
    /// UPDATE/DELETE … RETURNING 1, which EF Core sends to check that the row was there: buffered, with the expected row
    /// handed back at once.
    /// </summary>
    WriteReturningOne,

    /// <summary>A write that reads back store-generated values; impossible inside a D1 transaction.</summary>
    WriteReturningValues,
}

/// <summary>A savepoint statement, which a D1 transaction handles itself (D1 rejects them).</summary>
public enum D1SavepointAction
{
    Create,
    Release,
    RollbackTo,
}

/// <summary>Prepares EF Core's SQL for D1 (CF-02).</summary>
public static partial class D1Sql
{
    /// <summary>
    /// Recognises <c>SAVEPOINT x</c>, <c>RELEASE [SAVEPOINT] x</c> and <c>ROLLBACK [TRANSACTION] TO [SAVEPOINT] x</c>,
    /// which EF Core sends around a save inside a transaction the app opened.
    /// </summary>
    public static (D1SavepointAction Action, string Name)? Savepoint(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);
        if (SavepointPattern().Match(sql) is { Success: true } create)
        {
            return (D1SavepointAction.Create, create.Groups["name"].Value);
        }

        if (ReleasePattern().Match(sql) is { Success: true } release)
        {
            return (D1SavepointAction.Release, release.Groups["name"].Value);
        }

        return RollbackToPattern().Match(sql) is { Success: true } rollback
            ? (D1SavepointAction.RollbackTo, rollback.Groups["name"].Value)
            : null;
    }

    /// <summary>
    /// Replaces named parameters (<c>@p0</c>, <c>@__term_0</c>) with numbered ones (<c>?1</c>) in the order of
    /// <paramref name="parameters"/>, so binding never depends on where a name first appears. Text in quotes and
    /// comments is left alone. Refuses more than one statement per command: D1 would run only the first.
    /// </summary>
    public static D1Statement Bind(string sql, DbParameterCollection parameters)
    {
        ArgumentNullException.ThrowIfNull(sql);
        ArgumentNullException.ThrowIfNull(parameters);

        var positions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var values = new object?[parameters.Count];
        for (var i = 0; i < parameters.Count; i++)
        {
            positions[parameters[i].ParameterName.TrimStart('@', ':', '$')] = i + 1;
            values[i] = D1Values.ToJson(parameters[i]);
        }

        var text = new StringBuilder(sql.Length);
        var pos = 0;
        var ended = false;
        while (pos < sql.Length)
        {
            var c = sql[pos];
            if (ended && !char.IsWhiteSpace(c) && c != ';')
            {
                throw new D1Exception("D1 runs one statement per command; split this SQL: " + Shorten(sql));
            }

            switch (c)
            {
                case '\'' or '"' or '`':
                    pos = CopyQuoted(sql, pos, c, c, text);
                    continue;
                case '[':
                    pos = CopyQuoted(sql, pos, '[', ']', text);
                    continue;
                case '-' when Next(sql, pos) == '-':
                    pos = CopyUntil(sql, pos, "\n", text);
                    continue;
                case '/' when Next(sql, pos) == '*':
                    pos = CopyUntil(sql, pos, "*/", text);
                    continue;
                case ';':
                    ended = true;
                    text.Append(c);
                    pos++;
                    continue;
                case '@' or ':' or '$' when IsNameStart(Next(sql, pos)):
                    var end = pos + 1;
                    while (end < sql.Length && IsNamePart(sql[end]))
                    {
                        end++;
                    }

                    if (positions.TryGetValue(sql[(pos + 1)..end], out var position))
                    {
                        text.Append('?').Append(position.ToString(CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        text.Append(sql, pos, end - pos);
                    }

                    pos = end;
                    continue;
                default:
                    text.Append(c);
                    pos++;
                    continue;
            }
        }

        return new D1Statement(text.ToString(), values);
    }

    public static D1StatementKind Classify(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);
        if (ReadPattern().IsMatch(sql))
        {
            return D1StatementKind.Read;
        }

        if (ReturningOnePattern().IsMatch(sql))
        {
            return D1StatementKind.WriteReturningOne;
        }

        return ReturningPattern().IsMatch(sql) ? D1StatementKind.WriteReturningValues : D1StatementKind.Write;
    }

    private static char Next(string sql, int i) => i + 1 < sql.Length ? sql[i + 1] : '\0';

    private static bool IsNameStart(char c) => char.IsAsciiLetter(c) || c == '_';

    private static bool IsNamePart(char c) => char.IsAsciiLetterOrDigit(c) || c == '_';

    private static int CopyQuoted(string sql, int start, char open, char close, StringBuilder text)
    {
        var i = start + 1;
        while (i < sql.Length)
        {
            if (sql[i] == close)
            {
                // A doubled quote is an escaped quote, not the end.
                if (open != '[' && Next(sql, i) == close)
                {
                    i += 2;
                    continue;
                }

                i++;
                break;
            }

            i++;
        }

        text.Append(sql, start, i - start);
        return i;
    }

    private static int CopyUntil(string sql, int start, string terminator, StringBuilder text)
    {
        var end = sql.IndexOf(terminator, start + 2, StringComparison.Ordinal);
        end = end < 0 ? sql.Length : end + terminator.Length;
        text.Append(sql, start, end - start);
        return end;
    }

    private static string Shorten(string sql) => sql.Length <= 200 ? sql : sql[..200] + "…";

    [GeneratedRegex(@"^\s*SAVEPOINT\s+[""`\[]?(?<name>\w+)[""`\]]?\s*;?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SavepointPattern();

    [GeneratedRegex(@"^\s*RELEASE\s+(SAVEPOINT\s+)?[""`\[]?(?<name>\w+)[""`\]]?\s*;?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReleasePattern();

    [GeneratedRegex(@"^\s*ROLLBACK\s+(TRANSACTION\s+)?TO\s+(SAVEPOINT\s+)?[""`\[]?(?<name>\w+)[""`\]]?\s*;?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RollbackToPattern();

    [GeneratedRegex(@"^\s*(SELECT|WITH|VALUES|EXPLAIN|PRAGMA)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReadPattern();

    [GeneratedRegex(@"\bRETURNING\s+1\s*;?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReturningOnePattern();

    [GeneratedRegex(@"\bRETURNING\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReturningPattern();
}
