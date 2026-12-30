namespace ClamChart.Animation;

internal readonly record struct MorphView(double Elapsed, double FromMinimum, double FromMaximum, double ToMinimum, double ToMaximum, double ValueSpan, bool IsSeparate)
{
    private const double HiddenRatio = 1d / 4096;

    private const double Margin = 0.5;

    public double PositionTolerance => (FromMaximum - FromMinimum) * HiddenRatio;

    public double ValueTolerance => ValueSpan * HiddenRatio;

    public int GetSide(double position) => GetSide(position, FromMinimum, FromMaximum);

    public int GetTargetSide(double position) => GetSide(position, ToMinimum, ToMaximum);

    public bool IsFar(double position)
    {
        var margin = (FromMaximum - FromMinimum) * Margin;
        return GetSide(position, FromMinimum - margin, FromMaximum + margin) != 0;
    }

    private static int GetSide(double position, double minimum, double maximum) => position < minimum ? -1 : position > maximum ? 1 : 0;
}
