namespace ClamChart.Data;

using System.Collections;

internal static class DataSnapshotBuilder
{
    private const int InitialCapacity = 16;

    public static DataSnapshot Build(IEnumerable? source, ChartValueReader reader)
    {
        if (source is null)
        {
            return DataSnapshot.Empty;
        }

        if (reader.ReadsValuesDirectly)
        {
            if (source is IReadOnlyList<double> values)
            {
                return BuildValues(values);
            }

            if (source is IReadOnlyList<double?> nullableValues)
            {
                return BuildValues(nullableValues);
            }
        }

        return BuildItems(source, reader);
    }

    private static DataSnapshot BuildValues(IReadOnlyList<double> values)
    {
        var count = values.Count;
        var x = DataSnapshot.Rent<double>(count);
        var y = DataSnapshot.Rent<double>(count);
        for (var i = 0; i < count; i++)
        {
            x[i] = i;
            y[i] = values[i];
        }

        return new DataSnapshot(count, ChartXKind.Index, x, y, null, null, null, null);
    }

    private static DataSnapshot BuildValues(IReadOnlyList<double?> values)
    {
        var count = values.Count;
        var x = DataSnapshot.Rent<double>(count);
        var y = DataSnapshot.Rent<double>(count);
        for (var i = 0; i < count; i++)
        {
            x[i] = i;
            y[i] = values[i] ?? Double.NaN;
        }

        return new DataSnapshot(count, ChartXKind.Index, x, y, null, null, null, null);
    }

    private static DataSnapshot BuildItems(IEnumerable source, ChartValueReader reader)
    {
        var items = Collect(source, out var count);
        var sample = FindSample(items, count);
        var kind = reader.ResolveXKind(sample);
        var entries = sample is ChartEntry;
        var x = DataSnapshot.Rent<double>(count);
        var y = DataSnapshot.Rent<double>(count);
        var categories = kind == ChartXKind.Category ? DataSnapshot.Rent<string?>(count) : null;
        var labels = (reader.HasLabelSource || entries) ? DataSnapshot.Rent<string?>(count) : null;
        var colors = (reader.HasColorSource || entries) ? DataSnapshot.Rent<Color?>(count) : null;
        var maximums = (reader.HasMaximumSource || entries) ? DataSnapshot.Rent<double>(count) : null;
        var targets = (reader.HasTargetSource || entries) ? DataSnapshot.Rent<double>(count) : null;
        var lows = reader.HasLowSource ? DataSnapshot.Rent<double>(count) : null;
        var sizes = reader.HasSizeSource ? DataSnapshot.Rent<double>(count) : null;
        var colorValues = reader.HasColorValueSource ? DataSnapshot.Rent<double>(count) : null;
        var snapshot = new DataSnapshot(count, kind, x, y, items, categories, labels, colors, maximums, targets, lows, sizes, colorValues);
        try
        {
            for (var i = 0; i < count; i++)
            {
                var item = items[i];
                x[i] = reader.ReadX(item, i, kind);
                y[i] = reader.ReadY(item);
                categories?[i] = reader.ReadCategory(item);
                labels?[i] = reader.ReadLabel(item);
                colors?[i] = reader.ReadColor(item);
                maximums?[i] = reader.ReadMaximum(item);
                targets?[i] = reader.ReadTarget(item);
                lows?[i] = reader.ReadLow(item);
                sizes?[i] = reader.ReadSize(item);
                colorValues?[i] = reader.ReadColorValue(item);
            }
        }
        catch
        {
            snapshot.Dispose();
            throw;
        }

        return snapshot;
    }

    private static object?[] Collect(IEnumerable source, out int count)
    {
        if (source is IList list)
        {
            count = list.Count;
            var buffer = DataSnapshot.Rent<object?>(count);
            for (var i = 0; i < count; i++)
            {
                buffer[i] = list[i];
            }

            return buffer;
        }

        var items = DataSnapshot.Rent<object?>(InitialCapacity);
        count = 0;
        foreach (var item in source)
        {
            if (count == items.Length)
            {
                var larger = DataSnapshot.Rent<object?>(items.Length * 2);
                Array.Copy(items, larger, count);
                DataSnapshot.Return(items);
                items = larger;
            }

            items[count++] = item;
        }

        return items;
    }

    private static object? FindSample(object?[] items, int count)
    {
        for (var i = 0; i < count; i++)
        {
            if (items[i] is { } item)
            {
                return item;
            }
        }

        return null;
    }
}
