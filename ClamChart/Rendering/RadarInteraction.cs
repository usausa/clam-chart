namespace ClamChart.Rendering;

internal sealed class RadarInteraction : SelectionInteraction
{
    public bool IsTracking { get; set; }

    public int TrackedAxis { get; set; } = -1;

    public Point TrackPoint { get; set; }

    public bool TooltipVisible { get; set; }

    public string? TooltipHeader { get; set; }

    public List<int> TrackedIndices { get; } = [];

    public List<string?> TrackedTexts { get; } = [];

    public void ClearTracking()
    {
        IsTracking = false;
        TrackedAxis = -1;
        TooltipHeader = null;
        TrackedIndices.Clear();
        TrackedTexts.Clear();
    }
}
