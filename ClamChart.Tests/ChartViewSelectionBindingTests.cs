namespace ClamChart.Tests;

public sealed class ChartViewSelectionBindingTests
{
    public static TheoryData<string> Views => [nameof(ClamChartView), nameof(ClamRadarChartView), nameof(ClamPieChartView), nameof(ClamRadialBarView), nameof(ClamHeatmapView)];

    [Theory]
    [MemberData(nameof(Views))]
    public void ItemRefusedWhileItIsWrittenIsNotSelected(string name)
    {
        // Arrange
        using var view = Create(name);
        var target = GetTarget(view);
        var events = target.Record();
        view.PropertyChanged += (_, e) =>
        {
            if ((e.PropertyName == "SelectedItem") && ReferenceEquals(target.View.GetValue(target.Item), target.Entries[1]))
            {
                target.View.SetValue(target.Item, null);
            }
        };

        // Act
        view.SetValue(target.Items, target.CreateItems(1));

        // Assert
        Assert.Null(view.GetValue(target.Item));
        Assert.Equal(target.CreateItems(), view.GetValue(target.Items));
        Assert.Empty(target.GetIndexes());
        Assert.Empty(events);
    }

    [Theory]
    [MemberData(nameof(Views))]
    public void ItemsReplacedWhileTheyAreWrittenAreSelected(string name)
    {
        // Arrange
        using var view = Create(name);
        var target = GetTarget(view);
        view.SetValue(target.MultiSelectEnabled, true);
        var events = target.Record();
        view.PropertyChanged += (_, e) =>
        {
            if ((e.PropertyName == "SelectedItems") && (((ICollection)target.View.GetValue(target.Items)).Count == 1))
            {
                target.View.SetValue(target.Items, target.CreateItems(1, 2));
            }
        };

        // Act
        view.SetValue(target.Item, target.Entries[0]);

        // Assert
        Assert.Equal(target.CreateItems(1, 2), view.GetValue(target.Items));
        Assert.Same(target.Entries[1], view.GetValue(target.Item));
        Assert.Equal([1, 2], target.GetIndexes());
        Assert.Equal([target.Entries[1], target.Entries[2]], events[^1].NewItems.Select(static x => x.Item));
    }

    [Theory]
    [MemberData(nameof(Views))]
    public void TurningMultiSelectOffLeavesTheFirstItem(string name)
    {
        // Arrange
        using var view = Create(name);
        var target = GetTarget(view);
        view.SetValue(target.MultiSelectEnabled, true);
        view.SetValue(target.Items, target.CreateItems(2, 0));
        var events = target.Record();

        // Act
        view.SetValue(target.MultiSelectEnabled, false);

        // Assert
        Assert.Equal(target.CreateItems(2), view.GetValue(target.Items));
        Assert.Same(target.Entries[2], view.GetValue(target.Item));
        Assert.Equal([2], target.GetIndexes());
        Assert.Single(events);
    }

    [Theory]
    [MemberData(nameof(Views))]
    public void OnlyTheFirstItemIsSelectedWhenTheShorterListIsRefused(string name)
    {
        // Arrange
        using var view = Create(name);
        var target = GetTarget(view);
        view.SetValue(target.MultiSelectEnabled, true);
        view.SetValue(target.Items, target.CreateItems(2, 0));
        view.PropertyChanged += (_, e) =>
        {
            if ((e.PropertyName == "SelectedItems") && (((ICollection)target.View.GetValue(target.Items)).Count == 1))
            {
                target.View.SetValue(target.Items, target.CreateItems(2, 0));
            }
        };

        // Act
        view.SetValue(target.MultiSelectEnabled, false);

        // Assert
        Assert.Equal(target.CreateItems(2, 0), view.GetValue(target.Items));
        Assert.Equal([2], target.GetIndexes());
    }

    private static ChartViewBase Create(string name)
    {
        List<ChartEntry> entries = [new("A", 10), new("B", 20), new("C", 30)];
        return name switch
        {
            nameof(ClamChartView) => Bars(entries),
            nameof(ClamRadarChartView) => Radar(entries),
            nameof(ClamPieChartView) => Pie(entries),
            nameof(ClamRadialBarView) => Rings(entries),
            _ => Cells(entries)
        };
    }

    private static SelectionTarget GetTarget(ChartViewBase view) => view switch
    {
        ClamChartView x => new SelectionTarget(x, x.Series[0].ItemsSource, x.Series[0], ClamChartView.SelectedItemProperty, ClamChartView.SelectedItemsProperty, ClamChartView.MultiSelectEnabledProperty, ClamChartView.SelectionChangedCommandProperty, () => x.SelectedPoints),
        ClamRadarChartView x => new SelectionTarget(x, x.Series[0].ItemsSource, x.Series[0], ClamRadarChartView.SelectedItemProperty, ClamRadarChartView.SelectedItemsProperty, ClamRadarChartView.MultiSelectEnabledProperty, ClamRadarChartView.SelectionChangedCommandProperty, () => x.SelectedPoints),
        ClamPieChartView x => new SelectionTarget(x, x.ItemsSource, null, ClamPieChartView.SelectedItemProperty, ClamPieChartView.SelectedItemsProperty, ClamPieChartView.MultiSelectEnabledProperty, ClamPieChartView.SelectionChangedCommandProperty, () => x.SelectedPoints),
        ClamRadialBarView x => new SelectionTarget(x, x.ItemsSource, null, ClamRadialBarView.SelectedItemProperty, ClamRadialBarView.SelectedItemsProperty, ClamRadialBarView.MultiSelectEnabledProperty, ClamRadialBarView.SelectionChangedCommandProperty, () => x.SelectedPoints),
        ClamHeatmapView x => new SelectionTarget(x, x.ItemsSource, null, ClamHeatmapView.SelectedItemProperty, ClamHeatmapView.SelectedItemsProperty, ClamHeatmapView.MultiSelectEnabledProperty, ClamHeatmapView.SelectionChangedCommandProperty, () => x.SelectedPoints),
        _ => throw new NotSupportedException()
    };

    private static TestClamChartView Bars(IEnumerable<ChartEntry> entries)
    {
        var view = new TestClamChartView { SelectionMode = ChartSelectionMode.Item };
        view.Series.Add(new BarSeries { ItemsSource = entries });
        view.Paint(300, 300).Dispose();
        return view;
    }

    private static TestClamRadarChartView Radar(IEnumerable<ChartEntry> entries)
    {
        var view = new TestClamRadarChartView { SelectionMode = ChartSelectionMode.Item };
        view.Series.Add(new RadarSeries { ItemsSource = entries });
        view.Paint(300, 300).Dispose();
        return view;
    }

    private static TestClamPieChartView Pie(IEnumerable<ChartEntry> entries)
    {
        var view = new TestClamPieChartView { ItemsSource = entries, SelectionMode = ChartSelectionMode.Item };
        view.Paint(300, 300).Dispose();
        return view;
    }

    private static TestClamRadialBarView Rings(IEnumerable<ChartEntry> entries)
    {
        var view = new TestClamRadialBarView { ItemsSource = entries, SelectionMode = ChartSelectionMode.Item };
        view.Paint(300, 300).Dispose();
        return view;
    }

    private static TestClamHeatmapView Cells(IEnumerable<ChartEntry> entries)
    {
        var view = new TestClamHeatmapView { ItemsSource = entries, SelectionMode = ChartSelectionMode.Item };
        view.Paint(300, 300).Dispose();
        return view;
    }

    private sealed record SelectionTarget(ChartViewBase View, IEnumerable? Source, ChartSeries? Series, BindableProperty Item, BindableProperty Items, BindableProperty MultiSelectEnabled, BindableProperty Command, Func<SelectionPoints> Points)
    {
        public IReadOnlyList<ChartEntry> Entries => (IReadOnlyList<ChartEntry>)Source!;

        public int[] GetIndexes() => Points().GetIndexes();

        public object CreateItems(params int[] indexes) =>
            Series is null ? indexes.Select(x => (object)Entries[x]).ToArray() : indexes.Select(x => new ChartSelection(Series, Entries[x])).ToArray();

        public List<ChartSelectionChangedEventArgs> Record()
        {
            var events = new List<ChartSelectionChangedEventArgs>();
            View.SetValue(Command, new Command<ChartSelectionChangedEventArgs>(events.Add));
            return events;
        }
    }
}
