namespace ClamChart.Rendering;

internal static class ChartDash
{
    public static bool HasDash(DoubleCollection? pattern)
    {
        if (pattern is null)
        {
            return false;
        }

        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < pattern.Count; i++)
        {
            if (GetLength(pattern[i]) > 0)
            {
                return true;
            }
        }

        return false;
    }

    public static float GetLength(double value)
    {
        var length = (float)value;
        return Single.IsFinite(length) && (length > 0) ? length : 0;
    }
}
