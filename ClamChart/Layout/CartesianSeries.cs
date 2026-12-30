namespace ClamChart.Layout;

using ClamChart.Data;
using ClamChart.Rendering;

internal sealed record CartesianSeries
{
    public const double DefaultBarWidthRatio = 0.6;

    public required DataSnapshot Data { get; init; }

    public ChartSeriesKind Kind { get; init; }

    public ChartAxisTarget Axis { get; init; }

    public ChartLineInterpolation Interpolation { get; init; }

    public string? StackGroup { get; init; }

    public double? BaselineValue { get; init; }

    public double BarWidthRatio { get; init; } = DefaultBarWidthRatio;

    public double MaxBarWidth { get; init; } = 24;

    public bool IsBubble { get; init; }

    public double MinBubbleSize { get; init; }

    public double MaxBubbleSize { get; init; }

    public bool SizeIncludesZero { get; init; } = true;

    public bool IsVisible { get; init; } = true;

    public string? Title { get; init; }

    public bool LegendVisible { get; init; } = true;

    public ChartTextFormat ValueFormat { get; init; } = ChartTextFormat.Default;

    public IValueConverter? ValueConverter { get; init; }

    public Func<double, string>? ValueFormatter { get; init; }

    public IList<ChartThreshold>? Thresholds { get; init; }

    public ChartColorBy ColorBy { get; init; }

    public bool IsDashed { get; init; }

    public bool ConnectNulls { get; init; }

    public TimeSpan? MaxGap { get; init; }
}
