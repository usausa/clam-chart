namespace ClamChart.Rendering;

using SkiaSharp;

internal static class LinePathBuilder
{
    public static void ComputeTangents(ReadOnlySpan<float> along, ReadOnlySpan<float> across, Span<float> tangents, bool descending)
    {
        var last = along.Length - 1;
        for (var i = 0; i <= last; i++)
        {
            tangents[i] = GetTangent(
                along[i],
                across[i],
                i > 0 ? along[i - 1] : Single.NaN,
                i > 0 ? across[i - 1] : Single.NaN,
                i < last ? along[i + 1] : Single.NaN,
                i < last ? across[i + 1] : Single.NaN,
                descending);
        }
    }

    public static float GetTangent(float along, float across, float previousAlong, float previousAcross, float nextAlong, float nextAcross, bool descending)
    {
        var before = IsForward(previousAlong, along, descending) ? (across - (double)previousAcross) / (along - (double)previousAlong) : Double.NaN;
        var after = IsForward(along, nextAlong, descending) ? (nextAcross - (double)across) / (nextAlong - (double)along) : Double.NaN;
        if (!Double.IsFinite(before))
        {
            return Double.IsFinite(after) ? (float)after : 0;
        }

        if (!Double.IsFinite(after))
        {
            return (float)before;
        }

        if ((Math.Sign(before) * Math.Sign(after)) <= 0)
        {
            return 0;
        }

        var h0 = along - (double)previousAlong;
        var h1 = nextAlong - (double)along;
        var tangent = 3 * (h0 + h1) / ((((2 * h1) + h0) / before) + ((h1 + (2 * h0)) / after));
        return Double.IsFinite(tangent) ? (float)tangent : 0;
    }

    public static void AddLine(SKPathBuilder path, ReadOnlySpan<float> along, ReadOnlySpan<float> across, ReadOnlySpan<float> tangents, ChartLineInterpolation interpolation, bool horizontal, bool descending)
    {
        path.MoveTo(ToPoint(along[0], across[0], horizontal));
        if (along.Length == 1)
        {
            path.LineTo(ToPoint(along[0], across[0], horizontal));
            return;
        }

        for (var i = 1; i < along.Length; i++)
        {
            AddSegment(path, new CurveKnot(along[i - 1], across[i - 1], tangents[i - 1]), new CurveKnot(along[i], across[i], tangents[i]), interpolation, false, horizontal, descending);
        }
    }

    public static void AddReversedLine(SKPathBuilder path, ReadOnlySpan<float> along, ReadOnlySpan<float> across, ReadOnlySpan<float> tangents, ChartLineInterpolation interpolation, bool horizontal, bool descending)
    {
        var last = along.Length - 1;
        path.LineTo(ToPoint(along[last], across[last], horizontal));
        for (var i = last; i > 0; i--)
        {
            AddSegment(path, new CurveKnot(along[i - 1], across[i - 1], tangents[i - 1]), new CurveKnot(along[i], across[i], tangents[i]), interpolation, true, horizontal, descending);
        }
    }

    public static void AddSegment(SKPathBuilder path, CurveKnot start, CurveKnot end, ChartLineInterpolation shape, bool reversed, bool horizontal, bool descending)
    {
        var target = reversed ? start : end;
        switch (shape)
        {
            case ChartLineInterpolation.StepAfter:
                path.LineTo(ToPoint(end.Along, start.Across, horizontal));
                break;
            case ChartLineInterpolation.StepBefore:
                path.LineTo(ToPoint(start.Along, end.Across, horizontal));
                break;
            case ChartLineInterpolation.Smooth when IsForward(start.Along, end.Along, descending):
                var third = (end.Along - start.Along) / 3;
                var first = ToPoint(start.Along + third, start.Across + (start.Tangent * third), horizontal);
                var second = ToPoint(end.Along - third, end.Across - (end.Tangent * third), horizontal);
                path.CubicTo(reversed ? second : first, reversed ? first : second, ToPoint(target.Along, target.Across, horizontal));
                return;
        }

        path.LineTo(ToPoint(target.Along, target.Across, horizontal));
    }

    public static bool IsForward(float from, float to, bool descending) => descending ? to < from : to > from;

    public static SKPoint ToPoint(float along, float across, bool horizontal) => horizontal ? new SKPoint(across, along) : new SKPoint(along, across);
}
