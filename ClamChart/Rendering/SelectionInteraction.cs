namespace ClamChart.Rendering;

using ClamChart.Data;

internal abstract class SelectionInteraction
{
    private int stamp;

    public SelectionPoints Selected { get; private set; } = new();

    public SelectionPoints Previous { get; private set; } = new();

    public bool HasSelection => Selected.Count > 0;

    public double SelectionProgress { get; set; } = 1;

    public bool Select(SelectionTracker? tracker, bool category)
    {
        if (Selected.Matches(tracker, category))
        {
            return false;
        }

        (Previous, Selected) = (Selected, Previous);
        stamp++;
        Selected.Fill(tracker, category, stamp);
        return true;
    }
}
