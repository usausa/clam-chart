namespace ClamChart.Layout;

internal sealed class SeriesTones
{
    private readonly List<ChartThreshold> steps = [];

    public IReadOnlyList<ChartThreshold> Steps => steps;

    public bool IsActive => steps.Count > 0;

    public bool IsSplit { get; private set; }

    public bool IsUniform { get; private set; }

    public ChartThreshold? Last { get; private set; }

    public void Update(IList<ChartThreshold>? source, ChartColorBy colorBy)
    {
        ThresholdResolver.Sort(source, steps);
        IsSplit = IsActive && (colorBy == ChartColorBy.Value);
        IsUniform = IsSplit && Double.IsNegativeInfinity(steps[^1].Value);
        Last = null;
    }

    public void SetLast(double value) => Last = IsActive && !IsSplit ? ThresholdResolver.ResolveSorted(steps, value) : null;
}
