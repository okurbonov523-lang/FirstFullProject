namespace Application.Common;

public static class DateTimeHelper
{
    // Npgsql only accepts DateTime.Kind == Utc for "timestamp with time zone" columns.
    // DateTimes coming from JSON model binding (e.g. "2026-01-01") arrive as Kind=Unspecified,
    // so client-supplied dates must be normalized before they reach EF Core.
    public static DateTime EnsureUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    public static DateTime? EnsureUtc(DateTime? value) =>
        value.HasValue ? EnsureUtc(value.Value) : null;
}
