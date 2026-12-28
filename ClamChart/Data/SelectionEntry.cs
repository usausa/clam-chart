namespace ClamChart.Data;

internal readonly record struct SelectionEntry(ChartSeries? Series, object? Item, ChartSeries? Owner, SelectionPoint Point, bool IsFound);
