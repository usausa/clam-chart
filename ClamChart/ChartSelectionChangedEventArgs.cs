namespace ClamChart;

public sealed class ChartSelectionChangedEventArgs(IReadOnlyList<ChartSelection> oldItems, IReadOnlyList<ChartSelection> newItems) : EventArgs
{
    public IReadOnlyList<ChartSelection> OldItems { get; } = oldItems;

    public IReadOnlyList<ChartSelection> NewItems { get; } = newItems;
}
