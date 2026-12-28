namespace ClamChart.Tests;

internal static class TestSelectionPoints
{
    public static SelectionPoints Create(params int[] indexes) => Create(1, indexes);

    public static SelectionPoints Create(int stamp, int[] indexes)
    {
        var tracker = new SelectionTracker();
        foreach (var index in indexes)
        {
            tracker.Add(null, index, null, new SelectionPoint(0, index), true);
        }

        var points = new SelectionPoints();
        points.Fill(tracker, false, stamp);
        return points;
    }
}
