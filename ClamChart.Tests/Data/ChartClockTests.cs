namespace ClamChart.Tests.Data;

public sealed class ChartClockTests
{
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    public static TheoryData<string> Zones() => [.. TimeZoneInfo.GetSystemTimeZones().Select(static x => x.Id)];

    [Theory]
    [MemberData(nameof(Zones))]
    public void TimesAreConvertedLikeTheZone(string id)
    {
        // Arrange
        var zone = TimeZoneInfo.FindSystemTimeZoneById(id);
        var clock = new ChartClock(zone);
        var state = 17L;

        // Act & Assert
        for (var time = new DateTime(2015, 1, 1); time.Year < 2027; time = time.AddMinutes(1 + Next(ref state, 900)))
        {
            AssertConverted(clock, zone, time);
        }

        for (var i = 0; i < 2_000; i++)
        {
            AssertConverted(clock, zone, new DateTime(2000, 1, 1).AddMinutes(Next(ref state, 21_000_000)));
        }
    }

    [Fact]
    public void EveryMinuteAroundAChangeIsConverted()
    {
        // Arrange
        var clock = new ChartClock(NewYork);

        // Act & Assert
        foreach (var start in (DateTime[])[new(2026, 3, 5), new(2026, 10, 29)])
        {
            for (var i = 0; i < 6 * 24 * 60; i++)
            {
                AssertConverted(clock, NewYork, start.AddMinutes(i));
            }

            for (var i = 6 * 24 * 60; i >= 0; i--)
            {
                AssertConverted(clock, NewYork, start.AddMinutes(i));
            }
        }
    }

    [Fact]
    public void TimesOfTheOtherKindsKeepTheirInstant()
    {
        // Arrange
        var clock = new ChartClock(NewYork);
        var utc = new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);

        // Act & Assert
        Assert.Equal(utc.Ticks, clock.ToUtcTicks(utc));
        Assert.Equal(utc.Ticks, clock.ToUtcTicks(utc.ToLocalTime()));
        Assert.Equal(new DateTime(2026, 7, 1, 8, 0, 0), clock.ToZoneTime(utc.Ticks));
        Assert.Equal(DateTimeKind.Unspecified, clock.ToZoneTime(utc.Ticks).Kind);
    }

    [Theory]
    [InlineData("America/New_York")]
    [InlineData("Asia/Tokyo")]
    [InlineData("UTC")]
    public void TheEndsOfTheCalendarAreKeptInRange(string id)
    {
        // Arrange
        var clock = new ChartClock(TimeZoneInfo.FindSystemTimeZoneById(id));

        // Act & Assert
        foreach (var value in (DateTime[])[DateTime.MinValue, DateTime.MaxValue, DateTime.MinValue.AddDays(3), DateTime.MaxValue.AddDays(-3)])
        {
            Assert.InRange(clock.ToUtcTicks(value), 0, DateTime.MaxValue.Ticks);
            Assert.InRange(clock.ToZoneTicks(value.Ticks), 0, DateTime.MaxValue.Ticks);
        }

        Assert.Equal(0, new ChartClock(TimeZoneInfo.Utc).ToZoneTicks(Double.NaN));
        Assert.Equal(DateTime.MaxValue.Ticks, new ChartClock(TimeZoneInfo.Utc).ToZoneTicks(1e300));
    }

    [Fact]
    public void ChangesOfTheOffsetAreFound()
    {
        // Arrange
        var clock = new ChartClock(NewYork);
        var start = new DateTime(2025, 1, 1).Ticks;
        var end = new DateTime(2027, 1, 1).Ticks;

        // Act
        var changes = clock.FindChanges(start, end).Select(static x => new DateTime(x)).ToArray();
        var none = clock.FindChanges(new DateTime(2026, 5, 1).Ticks, new DateTime(2026, 6, 1).Ticks);

        // Assert
        Assert.Equal([new(2025, 3, 9, 7, 0, 0), new(2025, 11, 2, 6, 0, 0), new(2026, 3, 8, 7, 0, 0), new(2026, 11, 1, 6, 0, 0)], changes);
        Assert.Empty(none);
        Assert.Empty(new ChartClock(TimeZoneInfo.Utc).FindChanges(start, end));
    }

    [Fact]
    public void AClockIsForItsZone()
    {
        // Arrange
        var clock = new ChartClock(NewYork);

        // Act & Assert
        Assert.True(clock.IsFor(NewYork));
        Assert.False(clock.IsFor(TimeZoneInfo.Utc));
    }

    [Fact]
    public void ConvertingDoesNotAllocate()
    {
        // Arrange
        var clock = new ChartClock(NewYork);
        var start = new DateTime(2026, 1, 1);

        // Act
        var allocated = ChartAllocation.Measure(() =>
        {
            for (var i = 0; i < 400; i++)
            {
                clock.ToZoneTicks(clock.ToUtcTicks(start.AddDays(i)));
            }
        });

        // Assert
        Assert.Equal(0, allocated);
    }

    private static long Next(ref long state, int count)
    {
        state = (state * 48_271) % Int32.MaxValue;
        return state % count;
    }

    private static void AssertConverted(ChartClock clock, TimeZoneInfo zone, DateTime time)
    {
        var expected = time.Ticks - zone.GetUtcOffset(time).Ticks;
        var actual = clock.ToUtcTicks(time);
        Assert.True(expected == actual, $"{zone.Id} {time:O} {(actual - expected) / TimeSpan.TicksPerMinute}");
        var utc = DateTime.SpecifyKind(time, DateTimeKind.Utc);
        Assert.True((utc + zone.GetUtcOffset(utc)).Ticks == clock.ToZoneTicks(utc.Ticks), $"{zone.Id} {time:O}");
    }
}
