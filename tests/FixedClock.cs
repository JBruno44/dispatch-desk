namespace DispatchDesk.Tests;

// A clock stuck at noon on one date, so "today" in the tests never changes.
internal class FixedClock(DateOnly date) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
