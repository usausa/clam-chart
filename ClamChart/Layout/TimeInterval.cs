namespace ClamChart.Layout;

using ClamChart.Data;

internal readonly record struct TimeInterval(ChartDateTimeIntervalType Unit, int Count)
{
    public long MinimumTicks => Count <= (DateTime.MaxValue.Ticks / UnitTicks) ? Math.Max(Count, 1) * UnitTicks : DateTime.MaxValue.Ticks;

    public TimeLabelPrecision LabelPrecision => Unit switch
    {
        ChartDateTimeIntervalType.Months => Count < 2 ? TimeLabelPrecision.Day : TimeLabelPrecision.Month,
        ChartDateTimeIntervalType.Years => TimeLabelPrecision.Month,
        _ => GetFixedPrecision(MinimumTicks)
    };

    private long UnitTicks => Unit switch
    {
        ChartDateTimeIntervalType.Minutes => TimeSpan.TicksPerMinute,
        ChartDateTimeIntervalType.Hours => TimeSpan.TicksPerHour,
        ChartDateTimeIntervalType.Days => TimeSpan.TicksPerDay,
        ChartDateTimeIntervalType.Weeks => TimeSpan.TicksPerDay * 7,
        ChartDateTimeIntervalType.Months => TimeSpan.TicksPerDay * 28,
        ChartDateTimeIntervalType.Years => TimeSpan.TicksPerDay * 365,
        _ => TimeSpan.TicksPerSecond
    };

    public string GetTickFormat(double value, ChartClock clock, bool dayFirst)
    {
        var ticks = clock.ToDayTicks(value);
        return GetTickFormat(ticks, ticks - MinimumTicks, clock.StartsDay(value), LabelPrecision, dayFirst);
    }

    public static string GetTickFormat(long ticks, long previous, bool startsDay, TimeLabelPrecision precision, bool dayFirst)
    {
        if ((precision > TimeLabelPrecision.Minute) || ((ticks / TimeSpan.TicksPerDay) == (previous / TimeSpan.TicksPerDay)))
        {
            return GetDefaultFormat(precision, dayFirst);
        }

        return startsDay ? GetDefaultFormat(TimeLabelPrecision.Day, dayFirst) : GetTrackingFormat(precision, (ticks % TimeSpan.TicksPerDay) != 0, dayFirst);
    }

    public static TimeInterval FromUnits(ChartDateTimeIntervalType unit, double count)
    {
        while ((unit is > ChartDateTimeIntervalType.Seconds and < ChartDateTimeIntervalType.Months) && (Math.Abs(count - Math.Round(count)) > NiceScale.Tolerance))
        {
            (unit, count) = unit switch
            {
                ChartDateTimeIntervalType.Weeks => (ChartDateTimeIntervalType.Days, count * 7),
                ChartDateTimeIntervalType.Days => (ChartDateTimeIntervalType.Hours, count * 24),
                ChartDateTimeIntervalType.Hours => (ChartDateTimeIntervalType.Minutes, count * 60),
                _ => (ChartDateTimeIntervalType.Seconds, count * 60)
            };
        }

        return new TimeInterval(unit, (int)Math.Clamp(Math.Round(count, MidpointRounding.AwayFromZero), 1, Int32.MaxValue));
    }

    public static string GetDefaultFormat(TimeLabelPrecision precision, bool dayFirst) => precision switch
    {
        TimeLabelPrecision.Second => "HH:mm:ss",
        TimeLabelPrecision.Minute => "HH:mm",
        TimeLabelPrecision.Day => dayFirst ? "d/M" : "M/d",
        _ => "yyyy/M"
    };

    public static string GetTrackingFormat(TimeLabelPrecision precision, bool spansDays, bool dayFirst) => precision switch
    {
        TimeLabelPrecision.Second => spansDays ? (dayFirst ? "d/M HH:mm:ss" : "M/d HH:mm:ss") : "HH:mm:ss",
        TimeLabelPrecision.Minute => spansDays ? (dayFirst ? "d/M HH:mm" : "M/d HH:mm") : "HH:mm",
        _ => GetDefaultFormat(precision, dayFirst)
    };

    public static string GetYearTrackingFormat(TimeLabelPrecision precision, bool dayFirst) => precision switch
    {
        TimeLabelPrecision.Second => dayFirst ? "d/M/yyyy HH:mm:ss" : "yyyy/M/d HH:mm:ss",
        TimeLabelPrecision.Minute => dayFirst ? "d/M/yyyy HH:mm" : "yyyy/M/d HH:mm",
        TimeLabelPrecision.Day => dayFirst ? "d/M/yyyy" : "yyyy/M/d",
        _ => GetDefaultFormat(precision, dayFirst)
    };

    public static TimeLabelPrecision GetValuePrecision(ReadOnlySpan<double> values, TimeLabelPrecision precision, ChartClock clock)
    {
        foreach (var value in values)
        {
            if (precision == TimeLabelPrecision.Second)
            {
                break;
            }

            if (Double.IsFinite(value) && (value >= 0) && (value <= DateTime.MaxValue.Ticks))
            {
                var current = GetValuePrecision(clock.ToDayTicks(value));
                if (current < precision)
                {
                    precision = current;
                }
            }
        }

        return precision;
    }

    private static TimeLabelPrecision GetFixedPrecision(long ticks)
    {
        if ((ticks % TimeSpan.TicksPerMinute) != 0)
        {
            return TimeLabelPrecision.Second;
        }

        return (ticks % TimeSpan.TicksPerDay) != 0 ? TimeLabelPrecision.Minute : TimeLabelPrecision.Day;
    }

    private static TimeLabelPrecision GetValuePrecision(long ticks)
    {
        if ((ticks % TimeSpan.TicksPerMinute) != 0)
        {
            return TimeLabelPrecision.Second;
        }

        if ((ticks % TimeSpan.TicksPerDay) != 0)
        {
            return TimeLabelPrecision.Minute;
        }

        return new DateTime(ticks).Day != 1 ? TimeLabelPrecision.Day : TimeLabelPrecision.Month;
    }
}
