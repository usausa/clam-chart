namespace ClamChart.Layout;

internal static class ThresholdResolver
{
    public static void Sort(IList<ChartThreshold>? source, List<ChartThreshold> sorted)
    {
        sorted.Clear();
        if (source is null)
        {
            return;
        }

        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < source.Count; i++)
        {
            Insert(source[i], sorted);
        }
    }

    public static void Insert(ChartThreshold threshold, List<ChartThreshold> sorted)
    {
        var index = sorted.Count;
        while ((index > 0) && (sorted[index - 1].Value > threshold.Value))
        {
            index--;
        }

        sorted.Insert(index, threshold);
    }

    public static ChartThreshold? Resolve(IList<ChartThreshold> thresholds, double value)
    {
        if (!Double.IsFinite(value))
        {
            return null;
        }

        ChartThreshold? active = null;
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < thresholds.Count; i++)
        {
            var threshold = thresholds[i];
            if ((threshold.Value <= value) && ((active is null) || (threshold.Value >= active.Value)))
            {
                active = threshold;
            }
        }

        return active;
    }

    public static ChartThreshold? ResolveSorted(IReadOnlyList<ChartThreshold> sorted, double value)
    {
        if (!Double.IsFinite(value))
        {
            return null;
        }

        ChartThreshold? active = null;
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < sorted.Count; i++)
        {
            if (sorted[i].Value > value)
            {
                break;
            }

            active = sorted[i];
        }

        return active;
    }

    public static Color? GetColor(ChartThreshold? threshold, ChartStyle style) =>
        threshold is null ? null : threshold.Color ?? GetLevelColor(threshold.Level, style);

    public static Color? GetLevelColor(ChartThresholdLevel level, ChartStyle style) => level switch
    {
        ChartThresholdLevel.Good => style.GoodColor,
        ChartThresholdLevel.Warning => style.WarningColor,
        ChartThresholdLevel.Serious => style.SeriousColor,
        ChartThresholdLevel.Critical => style.CriticalColor,
        _ => null
    };
}
