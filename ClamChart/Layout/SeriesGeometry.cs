namespace ClamChart.Layout;

using ClamChart.Data;

internal sealed class SeriesGeometry : IDisposable
{
    private double[] x = [];
    private double[] start = [];
    private double[] end = [];
    private double[] value = [];
    private double[] size = [];
    private double[] colorValue = [];
    private bool[] outer = [];
    private int[] belowSeries = [];
    private int[] belowIndex = [];

    public int Count { get; private set; }

    public bool IsStacked { get; set; }

    public bool IsRange { get; set; }

    public bool HasColorValues { get; private set; }

    public int BarSlot { get; set; } = -1;

    public double BarOffset { get; private set; }

    public double BarWidth { get; private set; }

    public double BarHitStart { get; private set; }

    public double BarHitEnd { get; private set; }

    public bool IsSorted { get; private set; }

    public bool ConnectsNulls { get; private set; }

    public double LongestGap { get; private set; } = Double.PositiveInfinity;

    public bool IsLinked => ConnectsNulls || !Double.IsPositiveInfinity(LongestGap);

    public Span<double> X => x.AsSpan(0, Count);

    public Span<double> Start => start.AsSpan(0, Count);

    public Span<double> End => end.AsSpan(0, Count);

    public Span<double> Value => value.AsSpan(0, Count);

    public Span<double> Size => size.AsSpan(0, Count);

    public Span<double> ColorValue => HasColorValues ? colorValue.AsSpan(0, Count) : default;

    public Span<double> PaintedValue => HasColorValues ? ColorValue : Value;

    public Span<bool> Outer => outer.AsSpan(0, Count);

    public Span<int> BelowSeries => belowSeries.AsSpan(0, Count);

    public Span<int> BelowIndex => belowIndex.AsSpan(0, Count);

    public void Dispose()
    {
        Release();
        Count = 0;
    }

    public void Reset(int count)
    {
        if (x.Length < count)
        {
            Release();
            x = DataSnapshot.Rent<double>(count);
            start = DataSnapshot.Rent<double>(count);
            end = DataSnapshot.Rent<double>(count);
            value = DataSnapshot.Rent<double>(count);
            size = DataSnapshot.Rent<double>(count);
            outer = DataSnapshot.Rent<bool>(count);
            belowSeries = DataSnapshot.Rent<int>(count);
            belowIndex = DataSnapshot.Rent<int>(count);
        }

        Count = count;
        IsStacked = false;
        IsRange = false;
        HasColorValues = false;
        BarSlot = -1;
        PlaceBar(0, 0, 0, 0);
        IsSorted = false;
        Connect(false, Double.PositiveInfinity);
    }

    public void SetColorValues(ReadOnlySpan<double> source)
    {
        PrepareColorValues(!source.IsEmpty);
        source.CopyTo(ColorValue);
    }

    public void Connect(bool nulls, double longestGap)
    {
        ConnectsNulls = nulls;
        LongestGap = longestGap;
    }

    public bool HasPoint(int index) => Double.IsFinite(x[index]) && Double.IsFinite(end[index]);

    public bool IsCut(int from, int to) => Math.Abs(x[to] - x[from]) > LongestGap;

    public int SkipNulls(int index, int step)
    {
        while (ConnectsNulls && (index >= 0) && (index < Count) && !HasPoint(index))
        {
            index += step;
        }

        return index;
    }

    public int FindLinked(int index, int step)
    {
        var linked = SkipNulls(index + step, step);
        return (linked >= 0) && (linked < Count) && HasPoint(linked) && !IsCut(index, linked) ? linked : -1;
    }

    public void CopyShape(SeriesGeometry source)
    {
        IsStacked = source.IsStacked;
        IsRange = source.IsRange;
        PrepareColorValues(source.HasColorValues);
        BarSlot = source.BarSlot;
        PlaceBar(source.BarOffset, source.BarWidth, source.BarHitStart, source.BarHitEnd);
        IsSorted = source.IsSorted;
        Connect(source.ConnectsNulls, source.LongestGap);
    }

    public void PlaceBar(double offset, double width, double hitStart, double hitEnd)
    {
        BarOffset = offset;
        BarWidth = width;
        BarHitStart = hitStart;
        BarHitEnd = hitEnd;
    }

    public (double Start, double End) GetBarRange(double position) =>
        (position + BarOffset - (BarWidth / 2), position + BarOffset + (BarWidth / 2));

    public (double Start, double End) GetBarHitRange(double position) =>
        (position + BarHitStart, position + BarHitEnd);

    public void UpdateSorted()
    {
        var values = X;
        for (var i = 1; i < values.Length; i++)
        {
            if (!(values[i] >= values[i - 1]))
            {
                IsSorted = false;
                return;
            }
        }

        IsSorted = true;
    }

    private void PrepareColorValues(bool used)
    {
        HasColorValues = used;
        if (used && (colorValue.Length < Count))
        {
            DataSnapshot.Return(colorValue);
            colorValue = DataSnapshot.Rent<double>(Count);
        }
    }

    private void Release()
    {
        DataSnapshot.Return(x);
        DataSnapshot.Return(start);
        DataSnapshot.Return(end);
        DataSnapshot.Return(value);
        DataSnapshot.Return(size);
        DataSnapshot.Return(colorValue);
        DataSnapshot.Return(outer);
        DataSnapshot.Return(belowSeries);
        DataSnapshot.Return(belowIndex);
        x = [];
        start = [];
        end = [];
        value = [];
        size = [];
        colorValue = [];
        outer = [];
        belowSeries = [];
        belowIndex = [];
    }
}
