namespace ClamChart.Rendering;

using ClamChart.Layout;

internal sealed class CartesianInteraction : SelectionInteraction
{
    public bool IsTracking { get; set; }

    public bool IsCrosshair { get; set; }

    public bool IsFollowing { get; set; }

    public bool Snaps { get; set; } = true;

    public ChartAxisKind FollowKind { get; set; }

    public double FollowX { get; set; } = Double.NaN;

    public string? FollowCategory { get; set; }

    public double FollowOffset { get; set; }

    public double FollowAcross { get; set; } = Double.NaN;

    public double FollowValue { get; set; } = Double.NaN;

    public int LeadSeries { get; set; } = -1;

    public int LeadIndex { get; set; } = -1;

    public Point TrackPoint { get; set; }

    public bool TooltipVisible { get; set; }

    public string? TooltipHeader { get; set; }

    public List<int> TrackedIndices { get; } = [];

    public List<ChartTooltipText> TrackedTexts { get; } = [];

    public List<int> TrackedOrder { get; } = [];

    public void ClearTracking()
    {
        IsTracking = false;
        IsCrosshair = false;
        IsFollowing = false;
        FollowValue = Double.NaN;
        LeadSeries = -1;
        LeadIndex = -1;
        TooltipHeader = null;
        TrackedIndices.Clear();
        TrackedTexts.Clear();
        TrackedOrder.Clear();
    }
}
