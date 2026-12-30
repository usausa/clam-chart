namespace ClamChart.Layout;

internal readonly record struct LegendStatistics(int Count, double First, double Last, double Minimum, double Maximum, double Total)
{
    public double GetValue(ChartLegendSortKey key)
    {
        if (Count == 0)
        {
            return Double.NaN;
        }

        return key switch
        {
            ChartLegendSortKey.Last => Last,
            ChartLegendSortKey.First => First,
            ChartLegendSortKey.Min => Minimum,
            ChartLegendSortKey.Max => Maximum,
            ChartLegendSortKey.Mean => Total / Count,
            ChartLegendSortKey.Total => Total,
            ChartLegendSortKey.Count => Count,
            ChartLegendSortKey.Range => Maximum - Minimum,
            ChartLegendSortKey.Difference => Last - First,
            _ => Double.NaN
        };
    }
}
