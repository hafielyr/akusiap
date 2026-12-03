using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Akusiap.Infrastructure.Persistence;

/// <summary>
/// SQLite (and D1) store times as text without a zone (CF-01). The app only stores UTC, so values are written as UTC and
/// read back marked UTC, as PostgreSQL's <c>timestamptz</c> did.
/// </summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
