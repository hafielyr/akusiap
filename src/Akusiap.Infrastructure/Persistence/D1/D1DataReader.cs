using System.Collections;
using System.Data.Common;
using System.Globalization;

namespace Akusiap.Infrastructure.Persistence.D1;

/// <summary>
/// Rows from D1, already in memory. Values are what SQLite stores (long, double, string or DBNull); the typed getters
/// convert them the way Microsoft.Data.Sqlite does, so EF Core's SQLite mappings read them unchanged.
/// </summary>
internal sealed class D1DataReader(IReadOnlyList<string> columns, IReadOnlyList<object[]> rows, int recordsAffected) : DbDataReader
{
    private int _row = -1;
    private bool _closed;

    public override int FieldCount => columns.Count;

    public override bool HasRows => rows.Count > 0;

    public override bool IsClosed => _closed;

    public override int RecordsAffected => recordsAffected;

    public override int Depth => 0;

    public override object this[int ordinal] => GetValue(ordinal);

    public override object this[string name] => GetValue(GetOrdinal(name));

    public override bool Read() => ++_row < rows.Count;

    public override Task<bool> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Read());

    public override bool NextResult() => false;

    public override Task<bool> NextResultAsync(CancellationToken cancellationToken) => Task.FromResult(false);

    public override void Close() => _closed = true;

    public override string GetName(int ordinal) => columns[ordinal];

    public override int GetOrdinal(string name)
    {
        for (var i = 0; i < columns.Count; i++)
        {
            if (string.Equals(columns[i], name, StringComparison.Ordinal))
            {
                return i;
            }
        }

        for (var i = 0; i < columns.Count; i++)
        {
            if (string.Equals(columns[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(name), name, "No column with this name.");
    }

    public override bool IsDBNull(int ordinal) => Value(ordinal) is DBNull;

    public override Task<bool> IsDBNullAsync(int ordinal, CancellationToken cancellationToken) => Task.FromResult(IsDBNull(ordinal));

    public override object GetValue(int ordinal) => Value(ordinal);

    public override int GetValues(object[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var count = Math.Min(values.Length, FieldCount);
        for (var i = 0; i < count; i++)
        {
            values[i] = Value(i);
        }

        return count;
    }

    public override string GetDataTypeName(int ordinal) => Value(ordinal) switch
    {
        long => "INTEGER",
        double => "REAL",
        string => "TEXT",
        _ => "NULL",
    };

    public override Type GetFieldType(int ordinal) => Value(ordinal) switch
    {
        DBNull => typeof(object),
        var value => value.GetType(),
    };

    public override bool GetBoolean(int ordinal) => Value(ordinal) switch
    {
        long l => l != 0,
        double d => d != 0,
        string s => s is "1" || bool.Parse(s),
        var v => throw Cast(v, typeof(bool)),
    };

    public override byte GetByte(int ordinal) => checked((byte)GetInt64(ordinal));

    public override char GetChar(int ordinal) => Value(ordinal) is string { Length: > 0 } s ? s[0] : (char)GetInt64(ordinal);

    public override short GetInt16(int ordinal) => checked((short)GetInt64(ordinal));

    public override int GetInt32(int ordinal) => checked((int)GetInt64(ordinal));

    public override long GetInt64(int ordinal) => Value(ordinal) switch
    {
        long l => l,
        double d => (long)d,
        string s => long.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture),
        var v => throw Cast(v, typeof(long)),
    };

    public override double GetDouble(int ordinal) => Value(ordinal) switch
    {
        long l => l,
        double d => d,
        string s => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture),
        var v => throw Cast(v, typeof(double)),
    };

    public override float GetFloat(int ordinal) => (float)GetDouble(ordinal);

    public override decimal GetDecimal(int ordinal) => Value(ordinal) switch
    {
        long l => l,
        double d => (decimal)d,
        string s => decimal.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture),
        var v => throw Cast(v, typeof(decimal)),
    };

    public override string GetString(int ordinal) => Value(ordinal) switch
    {
        string s => s,
        long l => l.ToString(CultureInfo.InvariantCulture),
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        var v => throw Cast(v, typeof(string)),
    };

    public override DateTime GetDateTime(int ordinal) => Value(ordinal) is string s
        ? DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.None)
        : throw Cast(Value(ordinal), typeof(DateTime));

    public override Guid GetGuid(int ordinal) => Value(ordinal) is string s ? Guid.Parse(s) : throw Cast(Value(ordinal), typeof(Guid));

    public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) =>
        throw new NotSupportedException("D1 values arrive as JSON; binary columns are not used.");

    public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length)
    {
        var text = GetString(ordinal);
        if (buffer is null)
        {
            return text.Length;
        }

        var count = (int)Math.Min(length, Math.Max(0, text.Length - dataOffset));
        text.CopyTo((int)dataOffset, buffer, bufferOffset, count);
        return count;
    }

    public override T GetFieldValue<T>(int ordinal)
    {
        var type = typeof(T);
        object value = type switch
        {
            _ when type == typeof(object) => Value(ordinal),
            _ when type == typeof(bool) => GetBoolean(ordinal),
            _ when type == typeof(byte) => GetByte(ordinal),
            _ when type == typeof(short) => GetInt16(ordinal),
            _ when type == typeof(int) => GetInt32(ordinal),
            _ when type == typeof(long) => GetInt64(ordinal),
            _ when type == typeof(double) => GetDouble(ordinal),
            _ when type == typeof(float) => GetFloat(ordinal),
            _ when type == typeof(decimal) => GetDecimal(ordinal),
            _ when type == typeof(string) => GetString(ordinal),
            _ when type == typeof(char) => GetChar(ordinal),
            _ when type == typeof(DateTime) => GetDateTime(ordinal),
            _ when type == typeof(Guid) => GetGuid(ordinal),
            _ when type == typeof(DateOnly) => DateOnly.Parse(GetString(ordinal), CultureInfo.InvariantCulture),
            _ when type == typeof(TimeOnly) => TimeOnly.Parse(GetString(ordinal), CultureInfo.InvariantCulture),
            _ when type == typeof(TimeSpan) => TimeSpan.Parse(GetString(ordinal), CultureInfo.InvariantCulture),
            _ when type == typeof(DateTimeOffset) => DateTimeOffset.Parse(GetString(ordinal), CultureInfo.InvariantCulture),
            _ => Value(ordinal),
        };
        return (T)value;
    }

    public override Task<T> GetFieldValueAsync<T>(int ordinal, CancellationToken cancellationToken) => Task.FromResult(GetFieldValue<T>(ordinal));

    public override IEnumerator GetEnumerator() => new DbEnumerator(this, closeReader: false);

    private object Value(int ordinal) =>
        _row >= 0 && _row < rows.Count ? rows[_row][ordinal] : throw new InvalidOperationException("No current row; call Read first.");

    private static InvalidCastException Cast(object value, Type type) =>
        new($"Can't read the D1 value '{value}' ({value.GetType().Name}) as {type.Name}.");
}
