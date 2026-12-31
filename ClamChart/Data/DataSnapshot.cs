namespace ClamChart.Data;

using System.Buffers;
using System.Runtime.CompilerServices;

internal sealed class DataSnapshot : IDisposable
{
    private double[]? x;
    private double[]? y;
    private object?[]? items;
    private string?[]? categories;
    private string?[]? labels;
    private Color?[]? colors;
    private double[]? maximums;
    private double[]? targets;
    private double[]? lows;
    private double[]? sizes;
    private double[]? colorValues;

    public static DataSnapshot Empty { get; } = new(0, ChartXKind.Index, null, null, null, null, null, null);

    public int Count { get; private set; }

    public ChartXKind XKind { get; }

    public ReadOnlySpan<double> X => x.AsSpan(0, Count);

    public ReadOnlySpan<double> Y => y.AsSpan(0, Count);

    public ReadOnlySpan<double> Low => lows is null ? default : lows.AsSpan(0, Count);

    public ReadOnlySpan<double> Size => sizes is null ? default : sizes.AsSpan(0, Count);

    public ReadOnlySpan<double> ColorValue => colorValues is null ? default : colorValues.AsSpan(0, Count);

    public bool HasCategories => categories is not null;

    public bool HasLabels => labels is not null;

    public bool HasColors => colors is not null;

    public DataSnapshot(int count, ChartXKind xKind, double[]? x, double[]? y, object?[]? items, string?[]? categories, string?[]? labels, Color?[]? colors, double[]? maximums = null, double[]? targets = null, double[]? lows = null, double[]? sizes = null, double[]? colorValues = null)
    {
        Count = count;
        XKind = xKind;
        this.x = x;
        this.y = y;
        this.items = items;
        this.categories = categories;
        this.labels = labels;
        this.colors = colors;
        this.maximums = maximums;
        this.targets = targets;
        this.lows = lows;
        this.sizes = sizes;
        this.colorValues = colorValues;
    }

    public void Dispose()
    {
        Count = 0;
        Return(ref x);
        Return(ref y);
        Return(ref items);
        Return(ref categories);
        Return(ref labels);
        Return(ref colors);
        Return(ref maximums);
        Return(ref targets);
        Return(ref lows);
        Return(ref sizes);
        Return(ref colorValues);
    }

    public object? GetItem(int index) => items is null ? Y[index] : items[index];

    public bool HasFinitePoint()
    {
        var xs = X;
        var ys = Y;
        var lowValues = Low;
        for (var i = 0; i < ys.Length; i++)
        {
            if (Double.IsFinite(xs[i]) && Double.IsFinite(ys[i]) && (lowValues.IsEmpty || Double.IsFinite(lowValues[i])))
            {
                return true;
            }
        }

        return false;
    }

    public object? GetXValue(int index, ChartClock clock) => XKind switch
    {
        ChartXKind.Category => GetCategory(index),
        ChartXKind.Time => clock.ToZoneTime(X[index]),
        _ => X[index]
    };

    public double GetZoneX(int index, ChartClock clock) => XKind == ChartXKind.Time ? clock.ToZoneTicks(X[index]) : X[index];

    public bool HasItem(int index, object? item)
    {
        if (index >= Count)
        {
            return false;
        }

        return items is not null ? Equals(items[index], item) : (item is double value) && Y[index].Equals(value);
    }

    public int IndexOf(object? item, int start)
    {
        if (items is not null)
        {
            for (var i = start; i < Count; i++)
            {
                if (Equals(items[i], item))
                {
                    return i;
                }
            }
        }
        else if (item is double value)
        {
            var values = Y;
            for (var i = start; i < values.Length; i++)
            {
                if (values[i].Equals(value))
                {
                    return i;
                }
            }
        }

        return -1;
    }

    public string? GetCategory(int index) => categories?[index];

    public string? GetLabel(int index) => labels?[index];

    public Color? GetColor(int index) => colors?[index];

    public double GetMaximum(int index) => maximums is null ? Double.NaN : maximums[index];

    public double GetTarget(int index) => targets is null ? Double.NaN : targets[index];

    internal static T[] Rent<T>(int length) => length == 0 ? [] : ArrayPool<T>.Shared.Rent(length);

    internal static void Return<T>(T[] array)
    {
        if (array.Length > 0)
        {
            ArrayPool<T>.Shared.Return(array, RuntimeHelpers.IsReferenceOrContainsReferences<T>());
        }
    }

    private static void Return<T>(ref T[]? array)
    {
        if (array is not null)
        {
            Return(array);
            array = null;
        }
    }
}
