namespace ClamChart;

[Flags]
public enum ChartLegendValues
{
    None = 0,
    Last = 1,
    Min = 2,
    Max = 4,
    Mean = 8,
    First = 16,
    Total = 32,
    Count = 64,
    Range = 128,
    Difference = 256
}
