namespace ClamChart.Data;

internal sealed class SelectionPoints
{
    private readonly List<SelectionPoint> points = [];
    private readonly HashSet<SelectionPoint> lookup = [];

    public int Count => points.Count;

    public bool IsCategory { get; private set; }

    public int Stamp { get; private set; }

    public SelectionPoint this[int index] => points[index];

    public bool Matches(SelectionTracker? tracker, bool category)
    {
        var found = 0;
        for (var i = 0; i < (tracker?.Count ?? 0); i++)
        {
            var entry = tracker![i];
            if (!entry.IsFound)
            {
                continue;
            }

            if ((found >= points.Count) || (points[found] != entry.Point))
            {
                return false;
            }

            found++;
        }

        return (found == points.Count) && ((found == 0) || (IsCategory == category));
    }

    public void Fill(SelectionTracker? tracker, bool category, int stamp)
    {
        points.Clear();
        lookup.Clear();
        for (var i = 0; i < (tracker?.Count ?? 0); i++)
        {
            if (tracker![i] is { IsFound: true } entry)
            {
                points.Add(entry.Point);
            }
        }

        IsCategory = category;
        Stamp = stamp;
        if (points.Count > 1)
        {
            foreach (var point in points)
            {
                lookup.Add(point);
            }
        }
    }

    public bool Contains(SelectionPoint point) => points.Count switch
    {
        0 => false,
        1 => points[0] == point,
        _ => lookup.Contains(point)
    };

    public bool Contains(int index) => Contains(new SelectionPoint(0, index));

    public bool ContainsSeries(int series)
    {
        foreach (var point in points)
        {
            if (point.Series == series)
            {
                return true;
            }
        }

        return false;
    }
}
