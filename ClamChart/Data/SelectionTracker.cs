namespace ClamChart.Data;

internal sealed class SelectionTracker
{
    private readonly HashSet<SelectionPoint> taken = [];
    private List<SelectionEntry> entries = [];
    private List<SelectionEntry> previous = [];

    public int Count => entries.Count;

    public IReadOnlyList<ChartSelection> Items { get; private set; } = [];

    public SelectionEntry this[int index] => entries[index];

    public void Set(object? item)
    {
        BeginSet();
        if (item is not null)
        {
            Append(null, item);
        }

        previous.Clear();
    }

    public void Set(IReadOnlyList<ChartSelection> items, bool multiple)
    {
        BeginSet();
        var count = GetLimit(items.Count, multiple);
        for (var i = 0; i < count; i++)
        {
            Append(items[i].Series, items[i].Item);
        }

        previous.Clear();
    }

    public void Set(IReadOnlyList<object> items, bool multiple)
    {
        BeginSet();
        var count = GetLimit(items.Count, multiple);
        for (var i = 0; i < count; i++)
        {
            Append(null, items[i]);
        }

        previous.Clear();
    }

    public void Add(ChartSeries? series, object? item, ChartSeries? owner, SelectionPoint point, bool multiple)
    {
        if (!multiple)
        {
            entries.Clear();
        }

        entries.Add(new SelectionEntry(series, item, owner, point, true));
    }

    public void RemoveAt(int index) => entries.RemoveAt(index);

    public void Clear() => entries.Clear();

    public void Resolve(IReadOnlyList<ChartSeries> series, bool category)
    {
        taken.Clear();
        var count = 0;
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var isTaken = false;
            var point = FindPoint(series, entry, category, ref isTaken);
            if (point.IsValid)
            {
                taken.Add(point);
                var owner = series[point.Series];
                entries[count++] = new SelectionEntry(category ? null : owner, entry.Item, owner, point, true);
            }
            else if (!entry.IsFound && !isTaken)
            {
                entries[count++] = entry;
            }
        }

        entries.RemoveRange(count, entries.Count - count);
    }

    public void Resolve(DataSnapshot snapshot)
    {
        taken.Clear();
        var count = 0;
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var isTaken = false;
            var index = IsFree(snapshot, entry, 0) ? entry.Point.Index : FindIndex(snapshot, entry.Item, 0, ref isTaken);
            if (index >= 0)
            {
                var point = new SelectionPoint(0, index);
                taken.Add(point);
                entries[count++] = new SelectionEntry(null, entry.Item, null, point, true);
            }
            else if (!entry.IsFound && !isTaken)
            {
                entries[count++] = entry;
            }
        }

        entries.RemoveRange(count, entries.Count - count);
    }

    public bool Publish()
    {
        var changed = Items.Count != entries.Count;
        var isStale = changed;
        for (var i = 0; !changed && (i < entries.Count); i++)
        {
            var old = Items[i];
            var entry = entries[i];
            var isSameSeries = ReferenceEquals(old.Series, entry.Series);
            isStale |= !isSameSeries;
            changed = !Equals(old.Item, entry.Item) || (!isSameSeries && (old.Series is not null) && (entry.Series is not null));
        }

        if (isStale || changed)
        {
            var items = entries.Count == 0 ? [] : new ChartSelection[entries.Count];
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = new ChartSelection(entries[i].Series, entries[i].Item);
            }

            Items = items;
        }

        return changed;
    }

    public bool Matches(IReadOnlyList<ChartSelection> items, bool multiple)
    {
        if (GetLimit(items.Count, multiple) != Items.Count)
        {
            return false;
        }

        for (var i = 0; i < Items.Count; i++)
        {
            if (items[i] != Items[i])
            {
                return false;
            }
        }

        return true;
    }

    public bool Matches(IReadOnlyList<object> items, bool multiple)
    {
        if (GetLimit(items.Count, multiple) != Items.Count)
        {
            return false;
        }

        for (var i = 0; i < Items.Count; i++)
        {
            if (!Equals(items[i], Items[i].Item))
            {
                return false;
            }
        }

        return true;
    }

    public object[] CreateItems()
    {
        var items = Items.Count == 0 ? [] : new object[Items.Count];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = Items[i].Item!;
        }

        return items;
    }

    private static int GetLimit(int count, bool multiple) => multiple ? count : Math.Min(count, 1);

    private static int IndexOf(IReadOnlyList<ChartSeries> series, ChartSeries item)
    {
        for (var i = 0; i < series.Count; i++)
        {
            if (ReferenceEquals(series[i], item))
            {
                return i;
            }
        }

        return -1;
    }

    private void BeginSet()
    {
        (previous, entries) = (entries, previous);
        entries.Clear();
    }

    private void Append(ChartSeries? series, object? item)
    {
        for (var i = 0; i < previous.Count; i++)
        {
            var index = (entries.Count + i) % previous.Count;
            var entry = previous[index];
            if (entry.IsFound && Equals(entry.Item, item) && ((series is null) || ReferenceEquals(series, entry.Owner)))
            {
                previous[index] = default;
                entries.Add(new SelectionEntry(series, item, entry.Owner, entry.Point, false));
                return;
            }
        }

        entries.Add(new SelectionEntry(series, item, null, SelectionPoint.None, false));
    }

    private SelectionPoint FindPoint(IReadOnlyList<ChartSeries> series, SelectionEntry entry, bool category, ref bool isTaken)
    {
        var requested = category ? null : entry.Series;
        if (entry.Owner is { } owner)
        {
            var current = IndexOf(series, owner);
            if ((current >= 0) && (owner.IsVisible || (requested is not null)) && IsFree(owner.Snapshot, entry, current))
            {
                return new SelectionPoint(current, entry.Point.Index);
            }
        }

        var target = requested is null ? -1 : IndexOf(series, requested);
        if (target >= 0)
        {
            var index = FindIndex(series[target].Snapshot, entry.Item, target, ref isTaken);
            return index >= 0 ? new SelectionPoint(target, index) : SelectionPoint.None;
        }

        var hidden = SelectionPoint.None;
        for (var s = 0; s < series.Count; s++)
        {
            var visible = series[s].IsVisible;
            if (!visible && hidden.IsValid)
            {
                continue;
            }

            var index = FindIndex(series[s].Snapshot, entry.Item, s, ref isTaken);
            if (index < 0)
            {
                continue;
            }

            if (visible)
            {
                return new SelectionPoint(s, index);
            }

            hidden = new SelectionPoint(s, index);
        }

        return hidden;
    }

    private bool IsFree(DataSnapshot snapshot, SelectionEntry entry, int series) =>
        entry.Point.IsValid && snapshot.HasItem(entry.Point.Index, entry.Item) && !taken.Contains(new SelectionPoint(series, entry.Point.Index));

    private int FindIndex(DataSnapshot snapshot, object? item, int series, ref bool isTaken)
    {
        var index = snapshot.IndexOf(item, 0);
        while ((index >= 0) && taken.Contains(new SelectionPoint(series, index)))
        {
            isTaken = true;
            index = snapshot.IndexOf(item, index + 1);
        }

        return index;
    }
}
