namespace ClamChart.Tests;

internal static class ChartSelectionExtensions
{
    public static void Select(this ClamChartView view, int index) => view.SelectedItem = GetItem(view.Series.First(static x => x.IsVisible).ItemsSource, index);

    public static void Select(this ClamRadarChartView view, int index) => view.SelectedItem = GetItem(view.Series.First(static x => x.IsVisible).ItemsSource, index);

    public static void Select(this ClamPieChartView view, params int[] indexes) => view.SelectedItems = [.. indexes.Select(x => GetItem(view.ItemsSource, x))];

    public static void Select(this ClamRadialBarView view, params int[] indexes) => view.SelectedItems = [.. indexes.Select(x => GetItem(view.ItemsSource, x))];

    public static void Select(this ClamHeatmapView view, params int[] indexes) => view.SelectedItems = [.. indexes.Select(x => GetItem(view.ItemsSource, x))];

    public static ChartSelection At(this ChartSeries series, int index) => new(series, GetItem(series.ItemsSource, index));

    public static int GetSelectedIndex(this ClamChartView view) => GetIndex(view.SelectedPoints);

    public static int GetSelectedIndex(this ClamRadarChartView view) => GetIndex(view.SelectedPoints);

    public static int GetSelectedIndex(this ClamPieChartView view) => GetIndex(view.SelectedPoints);

    public static int GetSelectedIndex(this ClamRadialBarView view) => GetIndex(view.SelectedPoints);

    public static int GetSelectedIndex(this ClamHeatmapView view) => GetIndex(view.SelectedPoints);

    public static int[] GetIndexes(this SelectionPoints points) => [.. Enumerable.Range(0, points.Count).Select(x => points[x].Index)];

    private static int GetIndex(SelectionPoints points) => points.Count > 0 ? points[0].Index : -1;

    private static object GetItem(IEnumerable? source, int index) => source!.Cast<object>().ElementAt(index);
}
