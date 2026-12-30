namespace ClamChart.Layout;

using ClamChart.Data;

internal static class TickGenerator
{
    public const int MaxTickCount = 1000;

    public const double HorizontalLabelSpacing = 64;

    public const double VerticalLabelSpacing = 40;

    private const int MaxYear = 9999;

    private static readonly TimeInterval[] TimeIntervals =
    [
        new(ChartDateTimeIntervalType.Seconds, 1),
        new(ChartDateTimeIntervalType.Seconds, 2),
        new(ChartDateTimeIntervalType.Seconds, 5),
        new(ChartDateTimeIntervalType.Seconds, 10),
        new(ChartDateTimeIntervalType.Seconds, 15),
        new(ChartDateTimeIntervalType.Seconds, 30),
        new(ChartDateTimeIntervalType.Minutes, 1),
        new(ChartDateTimeIntervalType.Minutes, 2),
        new(ChartDateTimeIntervalType.Minutes, 5),
        new(ChartDateTimeIntervalType.Minutes, 10),
        new(ChartDateTimeIntervalType.Minutes, 15),
        new(ChartDateTimeIntervalType.Minutes, 30),
        new(ChartDateTimeIntervalType.Hours, 1),
        new(ChartDateTimeIntervalType.Hours, 3),
        new(ChartDateTimeIntervalType.Hours, 6),
        new(ChartDateTimeIntervalType.Hours, 12),
        new(ChartDateTimeIntervalType.Days, 1),
        new(ChartDateTimeIntervalType.Days, 2),
        new(ChartDateTimeIntervalType.Weeks, 1),
        new(ChartDateTimeIntervalType.Weeks, 2),
        new(ChartDateTimeIntervalType.Months, 1),
        new(ChartDateTimeIntervalType.Months, 2),
        new(ChartDateTimeIntervalType.Months, 3),
        new(ChartDateTimeIntervalType.Months, 6),
        new(ChartDateTimeIntervalType.Years, 1),
        new(ChartDateTimeIntervalType.Years, 2),
        new(ChartDateTimeIntervalType.Years, 5),
        new(ChartDateTimeIntervalType.Years, 10),
        new(ChartDateTimeIntervalType.Years, 20),
        new(ChartDateTimeIntervalType.Years, 50),
        new(ChartDateTimeIntervalType.Years, 100),
        new(ChartDateTimeIntervalType.Years, 200),
        new(ChartDateTimeIntervalType.Years, 500),
        new(ChartDateTimeIntervalType.Years, 1000),
        new(ChartDateTimeIntervalType.Years, 2000),
        new(ChartDateTimeIntervalType.Years, 5000)
    ];

    public static int GetMaxDivisions(double length, double spacing, int? maxLabelCount)
    {
        if (maxLabelCount is { } count)
        {
            return Math.Clamp(count - 1, 1, MaxTickCount);
        }

        return Double.IsFinite(length) && (length > 0) && (spacing > 0) ? Math.Max(1, (int)Math.Min(Math.Floor(length / spacing), MaxTickCount)) : 1;
    }

    public static void Numeric(AxisScale scale, List<double> ticks)
    {
        ticks.Clear();
        var interval = scale.Interval;
        if (!(interval > 0) || !(scale.Maximum >= scale.Minimum))
        {
            return;
        }

        var (first, count) = GetMultiples(scale, interval);
        if (count > MaxTickCount)
        {
            interval = NiceScale.Multiple(Math.Ceiling(count / MaxTickCount), interval);
            (first, count) = GetMultiples(scale, interval);
        }

        for (var i = 0; i < count; i++)
        {
            ticks.Add(NiceScale.Multiple(first + i, interval));
        }
    }

    public static void Aligned(AxisScale primary, IReadOnlyList<double> primaryTicks, AxisScale secondary, List<double> ticks)
    {
        ticks.Clear();
        var span = primary.Span;
        if (!(span > 0))
        {
            return;
        }

        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < primaryTicks.Count; i++)
        {
            var fraction = (primaryTicks[i] - primary.Minimum) / span;
            var value = (secondary.Minimum * (1 - fraction)) + (secondary.Maximum * fraction);
            ticks.Add(NiceScale.Snap(value, secondary.Interval));
        }
    }

    public static void Category(int count, List<double> ticks)
    {
        ticks.Clear();
        for (var i = 0; i < count; i++)
        {
            ticks.Add(i);
        }
    }

    public static TimeInterval SelectTimeInterval(double span, double length, int maxDivisions, double gap, TimeLabelWidths labelWidths, ChartDateTimeIntervalType minimumUnit = ChartDateTimeIntervalType.Auto)
    {
        foreach (var interval in TimeIntervals)
        {
            if (interval.Unit < minimumUnit)
            {
                continue;
            }

            if (!(span > 0))
            {
                return interval;
            }

            var ticks = (double)interval.MinimumTicks;
            if (((span / ticks) <= maxDivisions + NiceScale.Tolerance) && ((length * ticks / span) >= labelWidths.Get(interval.LabelPrecision) + gap))
            {
                return interval;
            }
        }

        return TimeIntervals[^1];
    }

    public static void Time(double minimum, double maximum, TimeInterval interval, DayOfWeek firstDayOfWeek, ChartClock clock, List<double> ticks)
    {
        ticks.Clear();
        if (!(maximum >= minimum))
        {
            return;
        }

        var start = ChartDateTime.ClampTicks(minimum);
        var end = ChartDateTime.ClampTicks(maximum);
        var first = clock.ToZoneTicks(start);
        var last = clock.ToZoneTicks(end);
        var count = Math.Max(interval.Count, 1);
        var origin = interval.Unit == ChartDateTimeIntervalType.Weeks ? (((int)firstDayOfWeek + 6) % 7) * TimeSpan.TicksPerDay : 0;
        var step = interval.Unit switch
        {
            ChartDateTimeIntervalType.Months => Widen(GetFirstMonth(first), GetMonth(new DateTime(last)), count),
            ChartDateTimeIntervalType.Years => Widen(GetFirstYear(first), new DateTime(last).Year, count),
            _ => WidenFixed(first, last, interval.MinimumTicks, origin)
        };
        var daily = (interval.MinimumTicks % TimeSpan.TicksPerDay) == 0;
        var reached = Int64.MinValue;
        var changes = clock.FindChanges(start, end);
        for (var i = 0; i <= changes.Count; i++)
        {
            var from = i > 0 ? changes[i - 1] : start;
            first = clock.ToZoneTicks(from);
            last = i < changes.Count ? clock.ToZoneTicks(changes[i] - TimeSpan.TicksPerSecond) : clock.ToZoneTicks(end);
            var added = ticks.Count;
            var next = daily ? Math.Max(first, reached + 1) : first;
            var midnight = first - (first % TimeSpan.TicksPerDay);
            if ((midnight != first) && clock.StartsDay(from))
            {
                Add(midnight, midnight);
                if (ticks.Count > added)
                {
                    ticks[added] = first;
                    next = first + 1;
                }
            }

            Add(next, last);
            if (ticks.Count > added)
            {
                reached = (long)ticks[^1];
            }

            for (; added < ticks.Count; added++)
            {
                ticks[added] -= first - from;
            }
        }

        void Add(long low, long high)
        {
            switch (interval.Unit)
            {
                case ChartDateTimeIntervalType.Months:
                    AddMonths(low, high, step, ticks);
                    break;
                case ChartDateTimeIntervalType.Years:
                    AddYears(low, high, step, ticks);
                    break;
                default:
                    AddFixed(low, high, step, origin, ticks);
                    break;
            }
        }
    }

    private static (double First, double Count) GetMultiples(AxisScale scale, double interval)
    {
        var first = Math.Ceiling((scale.Minimum / interval) - NiceScale.Tolerance);
        var last = Math.Floor((scale.Maximum / interval) + NiceScale.Tolerance);
        return (first, Math.Max(0, last - first + 1));
    }

    private static void AddFixed(long start, long end, long step, long offset, List<double> ticks)
    {
        var tick = GetFirstFixed(start, step, offset);
        while ((tick <= end) && (ticks.Count < MaxTickCount))
        {
            ticks.Add(tick);
            tick += step;
        }
    }

    private static long WidenFixed(long start, long end, long step, long offset)
    {
        var tick = GetFirstFixed(start, step, offset);
        return (tick <= end) && (((end - tick) / step) >= MaxTickCount) ? step * (((end - tick) / step / MaxTickCount) + 1) : step;
    }

    private static long GetMonth(DateTime date) => ((long)date.Year * 12) + date.Month - 1;

    private static long GetFirstMonth(long start)
    {
        var date = new DateTime(start);
        return date == new DateTime(date.Year, date.Month, 1) ? GetMonth(date) : GetMonth(date) + 1;
    }

    private static long GetFirstYear(long start)
    {
        var date = new DateTime(start);
        return date == new DateTime(date.Year, 1, 1) ? date.Year : date.Year + 1;
    }

    private static void AddMonths(long start, long end, long count, List<double> ticks)
    {
        var month = CeilingToMultiple(GetFirstMonth(start), count);
        while (((month / 12) <= MaxYear) && (ticks.Count < MaxTickCount))
        {
            var tick = new DateTime((int)(month / 12), (int)(month % 12) + 1, 1).Ticks;
            if (tick > end)
            {
                break;
            }

            ticks.Add(tick);
            month += count;
        }
    }

    private static void AddYears(long start, long end, long count, List<double> ticks)
    {
        var year = CeilingToMultiple(GetFirstYear(start), count);
        while ((year <= MaxYear) && (ticks.Count < MaxTickCount))
        {
            var tick = new DateTime((int)year, 1, 1).Ticks;
            if (tick > end)
            {
                break;
            }

            ticks.Add(tick);
            year += count;
        }
    }

    private static long GetFirstFixed(long start, long step, long offset)
    {
        var quotient = Math.DivRem(start - offset, step, out var remainder);
        return offset + ((remainder > 0 ? quotient + 1 : quotient) * step);
    }

    private static long Widen(long first, long last, long count)
    {
        var steps = (last - CeilingToMultiple(first, count)) / count;
        return steps >= MaxTickCount ? count * ((steps / MaxTickCount) + 1) : count;
    }

    private static long CeilingToMultiple(long value, long multiple) => ((value + multiple - 1) / multiple) * multiple;
}
