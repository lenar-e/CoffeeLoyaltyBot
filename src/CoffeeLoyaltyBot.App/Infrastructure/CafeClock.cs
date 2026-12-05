using CoffeeLoyaltyBot.App.Options;
using Microsoft.Extensions.Options;

namespace CoffeeLoyaltyBot.App.Infrastructure;

/// <summary>
/// Local time of the coffee shop (ADR-019): the current moment comes from <see cref="TimeProvider"/>,
/// the time zone from <c>Cafe:TimeZone</c>. Everything is stored in UTC; this class is the only place
/// that converts to the cafe's local time.
/// </summary>
public sealed class CafeClock(TimeProvider timeProvider, IOptions<CafeOptions> options)
{
    // The id is validated on start (AddAppOptions), so it is resolved once here.
    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    /// <summary>The current moment with the cafe's UTC offset.</summary>
    public DateTimeOffset LocalNow => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), _timeZone);

    /// <summary>Today's cafe day.</summary>
    public DateOnly Today => ToCafeDate(timeProvider.GetUtcNow());

    /// <summary>
    /// The cafe day of a moment: the calendar date in the cafe's time zone, not in UTC.
    /// For Moscow, 21:30 UTC on 5 December is 00:30 on 6 December.
    /// </summary>
    public DateOnly ToCafeDate(DateTimeOffset moment) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, _timeZone).DateTime);

    /// <summary>
    /// Whether the cafe's local time is within quiet hours <c>[start, end)</c>. The range may cross
    /// midnight (21:00–09:00); <paramref name="start"/> equal to <paramref name="end"/> means no quiet hours.
    /// </summary>
    public bool IsQuietHours(TimeOnly start, TimeOnly end) =>
        TimeOnly.FromDateTime(LocalNow.DateTime).IsBetween(start, end);
}
