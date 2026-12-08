using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Dsmnetwork.Data;

/// <summary>Stores DateTime values as UTC (required by PostgreSQL timestamptz) and reads them back as UTC.</summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

public class UtcNullableDateTimeConverter() : ValueConverter<DateTime?, DateTime?>(
    value => value.HasValue
        ? value.Value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        : value,
    value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
