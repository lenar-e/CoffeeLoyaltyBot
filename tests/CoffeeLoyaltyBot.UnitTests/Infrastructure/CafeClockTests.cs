using System.Globalization;
using CoffeeLoyaltyBot.App.Infrastructure;
using CoffeeLoyaltyBot.App.Options;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace CoffeeLoyaltyBot.UnitTests.Infrastructure;

public sealed class CafeClockTests
{
    // Moscow is UTC+3 all year round (no daylight saving time).
    private static readonly TimeOnly _quietStart = new(21, 0);
    private static readonly TimeOnly _quietEnd = new(9, 0);

    [Fact]
    public void LocalNow_UtcMoment_ReturnsCafeTimeWithCafeOffset()
    {
        var clock = CreateClock(DateTimeOffset.Parse("2026-12-05T18:00:00Z", CultureInfo.InvariantCulture));

        clock.LocalNow.ShouldBe(new DateTimeOffset(2026, 12, 5, 21, 0, 0, TimeSpan.FromHours(3)));
    }

    [Theory]
    [InlineData("2026-12-05T20:59:59Z", "2026-12-05")] // 23:59:59 in Moscow
    [InlineData("2026-12-05T21:00:00Z", "2026-12-06")] // midnight in Moscow, still 5 December in UTC
    [InlineData("2026-12-05T22:30:00+00:00", "2026-12-06")]
    [InlineData("2026-12-06T01:30:00+04:00", "2026-12-06")] // any offset is converted to the cafe's zone
    public void ToCafeDate_Moment_ReturnsDateInCafeTimeZone(string moment, string expected)
    {
        var clock = CreateClock(DateTimeOffset.UnixEpoch);

        var cafeDate = clock.ToCafeDate(DateTimeOffset.Parse(moment, CultureInfo.InvariantCulture));

        cafeDate.ShouldBe(DateOnly.Parse(expected, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Today_AfterMidnightInCafeButBeforeMidnightUtc_ReturnsNextDay()
    {
        var time = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-05T20:30:00Z", CultureInfo.InvariantCulture));
        var clock = CreateClock(time);
        clock.Today.ShouldBe(new DateOnly(2026, 12, 5));

        time.Advance(TimeSpan.FromHours(1)); // 21:30 UTC = 00:30 in Moscow

        clock.Today.ShouldBe(new DateOnly(2026, 12, 6));
    }

    [Theory]
    [InlineData("20:59", false)]
    [InlineData("21:00", true)]
    [InlineData("23:59", true)]
    [InlineData("00:00", true)]
    [InlineData("03:00", true)]
    [InlineData("08:59", true)]
    [InlineData("09:00", false)]
    [InlineData("12:00", false)]
    public void IsQuietHours_RangeAcrossMidnight_ChecksCafeLocalTime(string cafeTime, bool expected)
    {
        var clock = CreateClockAtCafeTime(cafeTime);

        clock.IsQuietHours(_quietStart, _quietEnd).ShouldBe(expected);
    }

    [Theory]
    [InlineData("12:59", false)]
    [InlineData("13:00", true)]
    [InlineData("14:59", true)]
    [InlineData("15:00", false)]
    public void IsQuietHours_RangeWithinOneDay_StartInclusiveEndExclusive(string cafeTime, bool expected)
    {
        var clock = CreateClockAtCafeTime(cafeTime);

        clock.IsQuietHours(new TimeOnly(13, 0), new TimeOnly(15, 0)).ShouldBe(expected);
    }

    [Theory]
    [InlineData("00:00")]
    [InlineData("12:00")]
    [InlineData("23:59")]
    public void IsQuietHours_StartEqualsEnd_IsNeverQuiet(string cafeTime)
    {
        var clock = CreateClockAtCafeTime(cafeTime);

        clock.IsQuietHours(new TimeOnly(0, 0), new TimeOnly(0, 0)).ShouldBeFalse();
    }

    // The cafe's local time on 5 December 2026; Moscow is UTC+3.
    private static CafeClock CreateClockAtCafeTime(string cafeTime)
    {
        var local = TimeOnly.Parse(cafeTime, CultureInfo.InvariantCulture);
        var moment = new DateTimeOffset(new DateOnly(2026, 12, 5), local, TimeSpan.FromHours(3));
        return CreateClock(moment);
    }

    private static CafeClock CreateClock(DateTimeOffset now) => CreateClock(new FakeTimeProvider(now));

    private static CafeClock CreateClock(TimeProvider time) =>
        new(time, new OptionsWrapper<CafeOptions>(new CafeOptions { TimeZone = "Europe/Moscow" }));
}
