namespace ClamChart.Data;

internal readonly record struct SelectionPoint(int Series, int Index)
{
    public static SelectionPoint None => new(-1, -1);

    public bool IsValid => (Series >= 0) && (Index >= 0);
}
