namespace ClamChart.Rendering;

internal sealed class HeatmapInteraction : SelectionInteraction
{
    public bool IsTracking { get; set; }

    public int TrackedCell { get; set; } = -1;

    public Point TrackPoint { get; set; }

    public bool TooltipVisible { get; set; }

    public string? TooltipHeader { get; set; }

    public List<ChartTooltipText> TrackedTexts { get; } = [];

    public void ClearTracking()
    {
        IsTracking = false;
        TrackedCell = -1;
        TooltipHeader = null;
        TrackedTexts.Clear();
    }
}
