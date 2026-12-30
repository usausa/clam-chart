namespace ClamChart.Data;

internal sealed class ChartClock
{
    private readonly TimeZoneInfo zone;
    private readonly TimeZoneInfo localZone = TimeZoneInfo.Local;
    private readonly ZoneOffsets offsets;
    private readonly ZoneOffsets localOffsets;

    public static ChartClock Utc { get; } = new(TimeZoneInfo.Utc);

    public ChartClock(TimeZoneInfo zone)
    {
        this.zone = zone;
        offsets = new ZoneOffsets(zone);
        localOffsets = zone.Equals(localZone) ? offsets : new ZoneOffsets(localZone);
    }

    public bool IsFor(TimeZoneInfo value) => zone.Equals(value) && ReferenceEquals(localZone, TimeZoneInfo.Local);

    public long ToUtcTicks(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value.Ticks,
        DateTimeKind.Local => localOffsets.TryGetOfWall(value.Ticks, out var offset) ? ChartDateTime.ClampTicks(value.Ticks - offset) : value.ToUniversalTime().Ticks,
        _ => ChartDateTime.ClampTicks(value.Ticks - (offsets.TryGetOfWall(value.Ticks, out var offset) ? offset : zone.GetUtcOffset(value).Ticks))
    };

    public long ToZoneTicks(long utcTicks)
    {
        var ticks = ChartDateTime.ClampTicks(utcTicks);
        return ChartDateTime.ClampTicks(ticks + offsets.Get(ticks));
    }

    public long ToZoneTicks(double utcTicks) => ToZoneTicks(ChartDateTime.ClampTicks(utcTicks));

    public long ToDayTicks(double utcTicks)
    {
        var ticks = ToZoneTicks(utcTicks);
        return StartsDay(utcTicks) ? ticks - (ticks % TimeSpan.TicksPerDay) : ticks;
    }

    public bool StartsDay(double utcTicks) => StartsDay(ChartDateTime.ClampTicks(utcTicks));

    public bool StartsDay(long utcTicks)
    {
        var ticks = ToZoneTicks(utcTicks);
        return offsets.TryGetBefore(utcTicks, out var before) ? (utcTicks - 1 + before) / TimeSpan.TicksPerDay < ticks / TimeSpan.TicksPerDay : (ticks % TimeSpan.TicksPerDay) == 0;
    }

    public DateTime ToZoneTime(long utcTicks) => new(ToZoneTicks(utcTicks));

    public DateTime ToZoneTime(double utcTicks) => new(ToZoneTicks(utcTicks));

    public IReadOnlyList<long> FindChanges(long start, long end) => offsets.FindChanges(start, end);
}
