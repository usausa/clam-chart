namespace ClamChart.Rendering;

using ClamChart.Data;

internal readonly record struct PieSelection(SelectionPoints? Previous, SelectionPoints? Current, double Progress, double Dimmed, double Explode)
{
    public double Alpha(int key) => Blend(Dims(Previous, key) ? Dimmed : 1, Dims(Current, key) ? Dimmed : 1);

    public double Offset(int key)
    {
        if (key < 0)
        {
            return 0;
        }

        var current = (Current is not null) && Current.Contains(key) ? Progress : 0;
        var previous = (Previous is not null) && Previous.Contains(key) ? 1 - Progress : 0;
        return Explode * (current + previous);
    }

    private static bool Dims(SelectionPoints? selected, int key) => (selected is not null) && !selected.Contains(key);

    private double Blend(double from, double to) => from + ((to - from) * Progress);
}
