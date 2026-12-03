using System.Globalization;

namespace Akusiap.Application.Common;

/// <summary>
/// A five-field cron expression (minute, hour, day of month, month, day of week), matched against UTC minutes (CF-01,
/// D-147). Fields take <c>*</c>, numbers, ranges <c>a-b</c>, steps <c>*/n</c> or <c>a-b/n</c>, and lists. As in cron,
/// when both day fields are restricted a day matches either of them.
/// </summary>
public sealed class CronSchedule
{
    private readonly bool[] _minutes;
    private readonly bool[] _hours;
    private readonly bool[] _days;
    private readonly bool[] _months;
    private readonly bool[] _weekdays;
    private readonly bool _anyDay;
    private readonly bool _anyWeekday;

    private CronSchedule(string[] fields)
    {
        _minutes = Field(fields[0], 0, 59);
        _hours = Field(fields[1], 0, 23);
        _days = Field(fields[2], 1, 31);
        _months = Field(fields[3], 1, 12);
        _weekdays = Field(fields[4].Replace("7", "0", StringComparison.Ordinal), 0, 6);
        _anyDay = fields[2] == "*";
        _anyWeekday = fields[4] == "*";
    }

    public static CronSchedule Parse(string expression)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expression);
        var fields = expression.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return fields.Length == 5 ? new CronSchedule(fields) : throw new FormatException($"'{expression}' needs five fields.");
    }

    /// <summary>Whether the schedule fires in the minute that contains <paramref name="utc"/>.</summary>
    public bool Matches(DateTime utc)
    {
        if (!_minutes[utc.Minute] || !_hours[utc.Hour] || !_months[utc.Month])
        {
            return false;
        }

        var day = _days[utc.Day];
        var weekday = _weekdays[(int)utc.DayOfWeek];
        return _anyDay || _anyWeekday ? day && weekday : day || weekday;
    }

    /// <summary>The latest minute in (<paramref name="after"/>, <paramref name="upTo"/>] when the schedule fires, if any.</summary>
    public DateTime? LastFiring(DateTime after, DateTime upTo)
    {
        for (var minute = Minute(upTo); minute > after; minute = minute.AddMinutes(-1))
        {
            if (Matches(minute))
            {
                return minute;
            }
        }

        return null;
    }

    public static DateTime Minute(DateTime utc) => new(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, 0, DateTimeKind.Utc);

    private static bool[] Field(string field, int min, int max)
    {
        var allowed = new bool[max + 1];
        foreach (var part in field.Split(','))
        {
            var (range, step) = part.Split('/') switch
            {
                [var r] => (r, 1),
                [var r, var s] when int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > 0 => (r, n),
                _ => throw new FormatException($"Bad cron field '{field}'."),
            };
            var (from, to) = range == "*" ? (min, max) : range.Split('-') switch
            {
                [var a] => (Number(a, min, max), step > 1 ? max : Number(a, min, max)),
                [var a, var b] => (Number(a, min, max), Number(b, min, max)),
                _ => throw new FormatException($"Bad cron field '{field}'."),
            };
            for (var value = from; value <= to; value += step)
            {
                allowed[value] = true;
            }
        }

        return allowed;
    }

    private static int Number(string text, int min, int max) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value >= min && value <= max
            ? value
            : throw new FormatException($"'{text}' is outside {min}-{max}.");
}
