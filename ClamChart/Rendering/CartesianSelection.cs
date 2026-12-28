namespace ClamChart.Rendering;

using ClamChart.Data;

internal readonly record struct CartesianSelection(bool Active, bool Category, int Series, int Index, double X, SelectionPoints? Points = null, HashSet<double>? Values = null)
{
    public bool DimsSeries(int series) => Active && !Category && !(Points?.ContainsSeries(series) ?? (series == Series));

    public bool DimsPoint(int series, int index, double x) => Active && !Matches(series, index, x);

    public bool Contains(int series, int index, double x) => Active && Matches(series, index, x);

    private bool Matches(int series, int index, double x)
    {
        if (Category)
        {
            return Values?.Contains(x) ?? x.Equals(X);
        }

        return Points?.Contains(new SelectionPoint(series, index)) ?? ((series == Series) && (index == Index));
    }
}
