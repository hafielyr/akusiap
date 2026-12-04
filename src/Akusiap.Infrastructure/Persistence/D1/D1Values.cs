using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Akusiap.Infrastructure.Persistence.D1;

/// <summary>A D1 error, or a statement this provider can't send to D1.</summary>
public sealed class D1Exception : DbException
{
    public D1Exception()
    {
    }

    public D1Exception(string message)
        : base(message)
    {
    }

    public D1Exception(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Values as Microsoft.Data.Sqlite binds and reads them, so EF Core's SQLite mappings behave the same on D1 as on a
/// local SQLite file: booleans are 0/1, Guids upper-case text, times ISO text.
/// </summary>
public static class D1Values
{
    /// <summary>JavaScript numbers are exact up to 2^53, so larger integers would change on the way to D1.</summary>
    public const long MaxSafeInteger = (1L << 53) - 1;

    public static object? ToJson(DbParameter parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        var value = parameter.Value;
        var sqliteType = (parameter as SqliteParameter)?.SqliteType;
        return value switch
        {
            null or DBNull => null,
            bool b => b ? 1L : 0L,
            string s => s,
            char c => c.ToString(),
            Guid when sqliteType == SqliteType.Blob => throw new D1Exception("Guids stored as BLOB can't be sent to D1; map them to TEXT."),
            Guid g => g.ToString().ToUpperInvariant(),
            DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture),
            DateTimeOffset d => d.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFFzzz", CultureInfo.InvariantCulture),
            DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            TimeOnly t => t.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture),
            TimeSpan t => t.ToString("c", CultureInfo.InvariantCulture),
            decimal m => m.ToString("0.0###########################", CultureInfo.InvariantCulture),
            double d when double.IsFinite(d) => d,
            float f when float.IsFinite(f) => (double)f,
            double or float => throw new D1Exception($"{value} can't be stored in D1."),
            ulong u => u <= MaxSafeInteger ? (long)u : u.ToString(CultureInfo.InvariantCulture),
            sbyte or byte or short or ushort or int or uint or long => Safe(Convert.ToInt64(value, CultureInfo.InvariantCulture)),
            byte[] => throw new D1Exception("Binary values can't be sent through the D1 gateway (JSON)."),
            Enum e => Safe(Convert.ToInt64(e, CultureInfo.InvariantCulture)),
            _ => throw new D1Exception($"Parameters of type {value.GetType()} are not supported on D1."),
        };
    }

    public static object FromJson(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => DBNull.Value,
        JsonValueKind.String => element.GetString()!,
        JsonValueKind.Number => element.TryGetInt64(out var l) ? l : element.GetDouble(),
        JsonValueKind.True => 1L,
        JsonValueKind.False => 0L,
        _ => throw new D1Exception($"D1 returned an unexpected value: {element.GetRawText()}"),
    };

    /// <summary>
    /// Integers beyond 2^53 (for example a made-up id in a URL) go as text, which keeps every digit: SQLite turns the
    /// text back into the same integer when it meets an INTEGER column.
    /// </summary>
    private static object Safe(long value) =>
        value is >= -MaxSafeInteger and <= MaxSafeInteger ? value : value.ToString(CultureInfo.InvariantCulture);
}
