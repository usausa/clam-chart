namespace ClamChart.Rendering;

using ClamChart.Data;

internal readonly record struct RadarSelection(SelectionPoints? Previous, SelectionPoints? Current, double Progress, double Dimmed)
{
    public double Alpha(int series) => Blend(Dims(Previous, series) ? Dimmed : 1, Dims(Current, series) ? Dimmed : 1);

    private static bool Dims(SelectionPoints? selected, int series) => (selected is not null) && !selected.ContainsSeries(series);

    private double Blend(double from, double to) => from + ((to - from) * Progress);
}
