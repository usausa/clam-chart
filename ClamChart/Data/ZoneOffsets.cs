namespace ClamChart.Data;

internal sealed class ZoneOffsets
{
    private const long Reach = TimeSpan.TicksPerDay * 7;

    private const long Margin = TimeSpan.TicksPerDay * 2;

    private const long MaxSteps = 4096;

    private readonly TimeZoneInfo zone;
    private readonly List<long> changes = [];
    private long from;
    private long until;
    private long offset;
    private bool startsWithChange;
    private bool endsWithChange;

    public ZoneOffsets(TimeZoneInfo zone)
    {
        this.zone = zone;
        if (zone.GetAdjustmentRules().Length == 0)
        {
            from = Int64.MinValue;
            until = Int64.MaxValue;
            offset = zone.BaseUtcOffset.Ticks;
        }
    }

    public long Get(long utcTicks)
    {
        if ((utcTicks < from) || (utcTicks >= until))
        {
            Find(utcTicks);
        }

        return offset;
    }

    public bool TryGetBefore(long utcTicks, out long value)
    {
        value = Get(utcTicks);
        if (!startsWithChange || (utcTicks != from))
        {
            return false;
        }

        value = Query(utcTicks - TimeSpan.TicksPerSecond);
        return true;
    }

    public bool TryGetOfWall(long wallTicks, out long value)
    {
        var utcTicks = wallTicks - offset;
        if (!IsNearChange(utcTicks) && ((utcTicks < from + Margin) || (utcTicks >= until - Margin)))
        {
            Find(ChartDateTime.ClampTicks(utcTicks));
            utcTicks = wallTicks - offset;
        }

        value = offset;
        return !IsNearChange(utcTicks);
    }

    public IReadOnlyList<long> FindChanges(long start, long end)
    {
        var current = Get(start);
        if (end < until)
        {
            return [];
        }

        changes.Clear();
        var step = Math.Max(Reach, ((end - start) / MaxSteps) + 1);
        var low = start;
        while (low < end)
        {
            var high = end - low > step ? low + step : end;
            var next = Query(high);
            if (next != current)
            {
                changes.Add(FindChange(low, high, current));
            }

            (low, current) = (high, next);
        }

        return changes;
    }

    private bool IsNearChange(long utcTicks) =>
        (startsWithChange && (Math.Abs(utcTicks - from) < Margin)) || (endsWithChange && (Math.Abs(utcTicks - until) < Margin));

    private long Query(long utcTicks) => zone.GetUtcOffset(new DateTime(utcTicks, DateTimeKind.Utc)).Ticks;

    private void Find(long utcTicks)
    {
        var current = Query(utcTicks);
        var start = Int64.MinValue + Margin;
        var startChanges = false;
        if (utcTicks > Reach)
        {
            start = utcTicks - Reach;
            var before = Query(start);
            startChanges = before != current;
            start = startChanges ? FindChange(start, utcTicks, before) : start;
        }

        var end = Int64.MaxValue - Margin;
        var endChanges = false;
        if (utcTicks < DateTime.MaxValue.Ticks - Reach)
        {
            end = utcTicks + Reach;
            endChanges = Query(end) != current;
            end = endChanges ? FindChange(utcTicks, end, current) : end;
        }

        if ((current == offset) && (from < until) && (start <= until) && (end >= from))
        {
            (start, startChanges) = from < start ? (from, startsWithChange) : (start, startChanges);
            (end, endChanges) = until > end ? (until, endsWithChange) : (end, endChanges);
        }

        (from, until, offset) = (start, end, current);
        (startsWithChange, endsWithChange) = (startChanges, endChanges);
    }

    private long FindChange(long low, long high, long before)
    {
        while (high - low > 1)
        {
            var middle = low + ((high - low) / 2);
            if (Query(middle) == before)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return (high + (TimeSpan.TicksPerSecond / 2)) / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond;
    }
}
