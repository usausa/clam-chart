namespace ClamChart.Rendering;

internal static class RangeDownsampler
{
    public static int Reduce(Span<float> along, Span<float> high, Span<float> low, int count, bool descending)
    {
        var write = 0;
        var start = 0;
        while (start < count)
        {
            if (!IsPoint(along, high, low, start))
            {
                Copy(along, high, low, start++, write++);
                continue;
            }

            var end = start;
            while ((end < count) && IsPoint(along, high, low, end))
            {
                end++;
            }

            var length = end - start;
            var target = Math.Max(4, (int)Math.Ceiling(Math.Abs(along[end - 1] - along[start]) * LttbDownsampler.PointsPerUnit));
            if (length <= target)
            {
                for (var i = start; i < end; i++)
                {
                    Copy(along, high, low, i, write++);
                }
            }
            else
            {
                write = ReduceRun(along, high, low, start, length, target, descending, write);
            }

            start = end;
        }

        return write;
    }

    private static bool IsPoint(ReadOnlySpan<float> along, ReadOnlySpan<float> high, ReadOnlySpan<float> low, int index) =>
        Single.IsFinite(along[index]) && Single.IsFinite(high[index]) && Single.IsFinite(low[index]);

    private static void Copy(Span<float> along, Span<float> high, Span<float> low, int from, int to)
    {
        along[to] = along[from];
        high[to] = high[from];
        low[to] = low[from];
    }

    private static int ReduceRun(Span<float> along, Span<float> high, Span<float> low, int start, int length, int target, bool descending, int write)
    {
        var last = start + length - 1;
        var buckets = (target - 2) / 2;
        var size = (double)(length - 2) / buckets;
        Copy(along, high, low, start, write++);
        for (var i = 0; i < buckets; i++)
        {
            var from = start + 1 + (int)Math.Floor(i * size);
            var to = i == buckets - 1 ? last : start + 1 + (int)Math.Floor((i + 1) * size);
            var highest = from;
            var lowest = from;
            for (var j = from + 1; j < to; j++)
            {
                highest = IsAbove(high[j], high[highest], descending) ? j : highest;
                lowest = IsAbove(low[lowest], low[j], descending) ? j : lowest;
            }

            Copy(along, high, low, Math.Min(highest, lowest), write++);
            if (highest != lowest)
            {
                Copy(along, high, low, Math.Max(highest, lowest), write++);
            }
        }

        Copy(along, high, low, last, write++);
        return write;
    }

    private static bool IsAbove(float value, float other, bool descending) => descending ? value < other : value > other;
}
