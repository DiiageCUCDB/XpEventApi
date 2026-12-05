using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DevFest.Infrastructure.Data;

/// <summary>PostgreSQL timestamptz only accepts UTC offsets; normalise incoming client values.</summary>
public sealed class UtcDateTimeOffsetConverter : ValueConverter<DateTimeOffset, DateTimeOffset>
{
    public UtcDateTimeOffsetConverter()
        : base(value => value.ToUniversalTime(), value => value)
    {
    }
}

public sealed class NullableUtcDateTimeOffsetConverter : ValueConverter<DateTimeOffset?, DateTimeOffset?>
{
    public NullableUtcDateTimeOffsetConverter()
        : base(value => value.HasValue ? value.Value.ToUniversalTime() : value, value => value)
    {
    }
}
