namespace ClamChart.Tests;

using SkiaSharp.Views.Maui;

public sealed class ClamChartViewSelectionTests
{
    [Fact]
    public void TappingAnotherSeriesOfTheSameItemRaisesTheChange()
    {
        // Arrange
        var entries = Entries(10, 20, 30);
        var first = new BarSeries { ItemsSource = entries };
        var second = new BarSeries { ItemsSource = entries };
        using var view = Chart(first, second);
        var events = Record(view);
        using var bitmap = view.Paint(360, 240);
        Tap(view, 0, 1);

        // Act
        Tap(view, 1, 1);

        // Assert
        Assert.Equal(2, events.Count);
        Assert.Equal([first.At(1)], events[1].OldItems);
        Assert.Equal([second.At(1)], events[1].NewItems);
        Assert.Equal([second.At(1)], view.SelectedItems);
    }

    [Fact]
    public void EqualItemKeepsItsPositionWhenTheDataChanges()
    {
        // Arrange
        var values = new ObservableCollection<double> { 10, 20, 10, 30 };
        using var view = Chart(new BarSeries { ItemsSource = values });
        view.OnAttached();
        using var first = view.Paint(360, 240);
        Tap(view, 0, 2);
        var events = Record(view);

        // Act
        values.Add(5);
        using var second = view.Paint(360, 240);

        // Assert
        Assert.Equal([2], view.SelectedPoints.GetIndexes());

        // Act
        values.Insert(0, 7);
        using var third = view.Paint(360, 240);

        // Assert
        Assert.Equal([1], view.SelectedPoints.GetIndexes());
        Assert.Empty(events);
    }

    [Fact]
    public void EqualItemsStayApartWhenTheDataMoves()
    {
        // Arrange
        var values = new ObservableCollection<double> { 10, 20, 10, 30 };
        using var view = Chart(new BarSeries { ItemsSource = values });
        view.MultiSelectEnabled = true;
        view.OnAttached();
        using var first = view.Paint(360, 240);
        Tap(view, 0, 0);
        Tap(view, 0, 2);

        // Act
        values.Insert(0, 7);
        using var second = view.Paint(360, 240);

        // Assert
        Assert.Equal([1, 3], view.SelectedPoints.GetIndexes());
    }

    [Fact]
    public void TapsAddAndRemoveInTheOrderOfTheTaps()
    {
        // Arrange
        var series = new BarSeries { ItemsSource = Entries(10, 20, 30) };
        using var view = Chart(series);
        view.MultiSelectEnabled = true;
        var events = Record(view);
        using var bitmap = view.Paint(360, 240);

        // Act
        Tap(view, 0, 2);
        Tap(view, 0, 0);

        // Assert
        Assert.Equal([series.At(2), series.At(0)], view.SelectedItems);
        Assert.Same(series.At(2).Item, view.SelectedItem);

        // Act
        Tap(view, 0, 2);

        // Assert
        Assert.Equal([series.At(0)], view.SelectedItems);
        Assert.Same(series.At(0).Item, view.SelectedItem);
        Assert.Equal([0, 1, 2], events.Select(static x => x.OldItems.Count));
        Assert.Equal([1, 2, 1], events.Select(static x => x.NewItems.Count));
    }

    [Fact]
    public void SingleSelectionReplacesTheLastOne()
    {
        // Arrange
        var series = new BarSeries { ItemsSource = Entries(10, 20, 30) };
        using var view = Chart(series);
        using var bitmap = view.Paint(360, 240);

        // Act
        Tap(view, 0, 2);
        Tap(view, 0, 0);

        // Assert
        Assert.Equal([series.At(0)], view.SelectedItems);
    }

    [Fact]
    public void EmptyAreaTapClearsEverySelection()
    {
        // Arrange
        var series = new LineSeries { ItemsSource = Entries(10, 20, 30) };
        using var view = Chart(series);
        view.MultiSelectEnabled = true;
        view.TouchMode = ChartTouchMode.Interactive;
        using var bitmap = view.Paint(360, 240);
        view.SelectedItems = [series.At(0), series.At(1)];
        var events = Record(view);

        // Act
        Tap(view, new Point(view.ChartLayout.XAxis.ToPixel(2), view.ChartLayout.PlotBounds.Bottom - 1));

        // Assert
        Assert.Empty(view.SelectedItems);
        Assert.Null(view.SelectedItem);
        Assert.Equal(2, Assert.Single(events).OldItems.Count);
    }

    [Fact]
    public void CategoryTapRemovesEveryPointOfTheColumn()
    {
        // Arrange
        var first = new BarSeries { ItemsSource = Entries(10, 20, 30) };
        var second = new BarSeries { ItemsSource = Entries(5, 6, 7) };
        using var view = Chart(first, second);
        view.SelectionMode = ChartSelectionMode.Category;
        view.MultiSelectEnabled = true;
        using var bitmap = view.Paint(360, 240);
        view.SelectedItems = [first.At(1), second.At(2), second.At(1)];

        // Act
        Tap(view, 1, 1);

        // Assert
        Assert.Equal([new ChartSelection(null, second.At(2).Item)], view.SelectedItems);

        // Act
        Tap(view, 1, 0);

        // Assert
        Assert.Equal([new ChartSelection(null, second.At(2).Item), new ChartSelection(null, first.At(0).Item)], view.SelectedItems);
    }

    [Fact]
    public void RemovedItemLeavesTheOthersSelected()
    {
        // Arrange
        var entries = new ObservableCollection<ChartEntry>(Entries(10, 20, 30));
        var series = new BarSeries { ItemsSource = entries };
        using var view = Chart(series);
        view.MultiSelectEnabled = true;
        view.OnAttached();
        TestDispatcher.Current.RunPending();
        view.SelectedItems = [series.At(0), series.At(2)];
        var kept = entries[2];
        var events = Record(view);

        // Act
        entries.RemoveAt(0);
        TestDispatcher.Current.RunPending();

        // Assert
        Assert.Equal([new ChartSelection(series, kept)], view.SelectedItems);
        Assert.Same(kept, view.SelectedItem);
        Assert.Equal([1], view.SelectedPoints.GetIndexes());
        Assert.Single(events);
    }

    [Fact]
    public void ItemRemovedFromItsSeriesDoesNotMoveToAnotherSeries()
    {
        // Arrange
        var shared = Entries(10, 20);
        var source = new ObservableCollection<ChartEntry>(shared);
        var second = new BarSeries { ItemsSource = source };
        using var view = Chart(new BarSeries { ItemsSource = shared }, second);
        view.OnAttached();
        TestDispatcher.Current.RunPending();
        view.SelectedItems = [second.At(1)];

        // Act
        source.RemoveAt(1);
        TestDispatcher.Current.RunPending();

        // Assert
        Assert.Empty(view.SelectedItems);
    }

    [Fact]
    public void SelectionFollowsTheItemToARebuiltSeries()
    {
        // Arrange
        var entries = Entries(10, 20);
        using var view = Chart(new BarSeries { ItemsSource = entries });
        TestDispatcher.Current.RunPending();
        view.SelectedItem = entries[1];
        var rebuilt = new BarSeries { ItemsSource = entries };

        // Act
        view.Series[0] = rebuilt;
        TestDispatcher.Current.RunPending();

        // Assert
        Assert.Equal([rebuilt.At(1)], view.SelectedItems);
    }

    [Fact]
    public void ItemWithoutASeriesPrefersAVisibleSeries()
    {
        // Arrange
        var entries = Entries(10, 20);
        var hidden = new BarSeries { ItemsSource = entries, IsVisible = false };
        var visible = new BarSeries { ItemsSource = entries };
        using var view = Chart(hidden, visible);
        TestDispatcher.Current.RunPending();

        // Act
        view.SelectedItems = [new ChartSelection(null, entries[1])];

        // Assert
        Assert.Equal([visible.At(1)], view.SelectedItems);

        // Act
        view.SelectedItems = [hidden.At(1)];

        // Assert
        Assert.Equal([hidden.At(1)], view.SelectedItems);
    }

    [Fact]
    public void SameItemTwiceIsSelectedOnce()
    {
        // Arrange
        var series = new BarSeries { ItemsSource = Entries(10, 20) };
        using var view = Chart(series);
        view.MultiSelectEnabled = true;
        TestDispatcher.Current.RunPending();

        // Act
        view.SelectedItems = [series.At(1), series.At(1)];

        // Assert
        Assert.Equal([series.At(1)], view.SelectedItems);
    }

    [Fact]
    public void ItemThatHasNotArrivedStaysWhenAnotherIsTapped()
    {
        // Arrange
        var entries = new ObservableCollection<ChartEntry>(Entries(10, 20));
        var late = new ChartEntry("Late", 30);
        var series = new BarSeries { ItemsSource = entries };
        using var view = Chart(series);
        view.MultiSelectEnabled = true;
        view.OnAttached();
        using var first = view.Paint(360, 240);
        view.SelectedItem = late;

        // Act
        Tap(view, 0, 0);

        // Assert
        Assert.Equal([new ChartSelection(null, late), series.At(0)], view.SelectedItems);
        Assert.Equal([0], view.SelectedPoints.GetIndexes());

        // Act
        entries.Add(late);
        using var second = view.Paint(360, 240);

        // Assert
        Assert.Equal([2, 0], view.SelectedPoints.GetIndexes());
    }

    [Theory]
    [InlineData(ChartSelectionMode.Item)]
    [InlineData(ChartSelectionMode.Category)]
    public void EmptyAreaTapClearsAnItemThatHasNotArrived(ChartSelectionMode mode)
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = Entries(10, 20, 30) });
        view.SelectionMode = mode;
        view.MultiSelectEnabled = true;
        view.TouchMode = ChartTouchMode.Interactive;
        using var bitmap = view.Paint(360, 240);
        var layout = view.ChartLayout;
        view.SelectedItem = new ChartEntry("Late", 30);

        // Act
        Tap(view, new Point(layout.XAxis.ToPixel(1), layout.YAxis.ToPixel(20)));

        // Assert
        Assert.Equal(2, view.SelectedItems.Count);
        Assert.Equal([1], view.SelectedPoints.GetIndexes());

        // Act
        Tap(view, new Point(layout.XAxis.ToPixel(1), layout.YAxis.ToPixel(20)));

        // Assert
        Assert.Single(view.SelectedItems);

        // Act
        Tap(view, new Point(layout.PlotBounds.X - 4, layout.PlotBounds.Bottom + 4));

        // Assert
        Assert.Empty(view.SelectedItems);
        Assert.Null(view.SelectedItem);
    }

    [Fact]
    public void ListWithAnotherSeriesOfTheSameItemRaisesTheChange()
    {
        // Arrange
        var entries = Entries(10, 20, 30);
        using var view = Chart(new BarSeries { ItemsSource = entries }, new BarSeries { ItemsSource = entries });
        view.SelectedItems = [view.Series[0].At(1)];
        var events = Record(view);

        // Act
        view.SelectedItems = [view.Series[1].At(1)];

        // Assert
        var args = Assert.Single(events);
        Assert.Equal([view.Series[0].At(1)], args.OldItems);
        Assert.Equal([view.Series[1].At(1)], args.NewItems);
    }

    [Fact]
    public void TappingAnotherEqualItemRaisesTheChange()
    {
        // Arrange
        using var view = Chart(new BarSeries { ItemsSource = new List<double> { 10, 10, 10 } });
        using var bitmap = view.Paint(360, 240);
        var events = Record(view);

        // Act
        Tap(view, 0, 0);
        Tap(view, 0, 2);

        // Assert
        Assert.Equal(2, events.Count);
        Assert.Equal([2], view.SelectedPoints.GetIndexes());
    }

    [Fact]
    public void EqualItemOfAHiddenSeriesKeepsItsPosition()
    {
        // Arrange
        var values = new ObservableCollection<double> { 10, 10, 10 };
        var series = new BarSeries { ItemsSource = values };
        using var view = Chart(series, new BarSeries { ItemsSource = Entries(1, 2, 3) });
        view.OnAttached();
        using var first = view.Paint(360, 240);
        Tap(view, 0, 2);
        series.IsVisible = false;

        // Act
        values.Add(20);
        using var second = view.Paint(360, 240);

        // Assert
        Assert.Equal([2], view.SelectedPoints.GetIndexes());
        Assert.Same(series, Assert.Single(view.SelectedItems).Series);
    }

    [Fact]
    public void CategoryMovesToTheVisibleSeriesWhenItsSeriesIsHidden()
    {
        // Arrange
        var entries = new ObservableCollection<ChartEntry>(Entries(10, 20, 30));
        var series = new BarSeries { ItemsSource = entries };
        using var view = Chart(series, new BarSeries { ItemsSource = entries });
        view.SelectionMode = ChartSelectionMode.Category;
        view.OnAttached();
        using var first = view.Paint(360, 240);
        Tap(view, 0, 1);
        series.IsVisible = false;

        // Act
        entries.Add(new ChartEntry("C3", 40));
        using var second = view.Paint(360, 240);

        // Assert
        Assert.Equal(new SelectionPoint(1, 1), view.SelectedPoints[0]);
    }

    [Fact]
    public void ItemOnlyInAHiddenSeriesIsSelectedThere()
    {
        // Arrange
        var hidden = new BarSeries { ItemsSource = Entries(1, 2, 3), IsVisible = false };
        using var view = Chart(new BarSeries { ItemsSource = Entries(10, 20, 30) }, hidden);
        using var bitmap = view.Paint(360, 240);

        // Act
        view.SelectedItem = hidden.At(1).Item;

        // Assert
        Assert.Equal([hidden.At(1)], view.SelectedItems);
    }

    [Fact]
    public void EqualItemsStayApartWhenAnItemIsInserted()
    {
        // Arrange
        var values = new ObservableCollection<double> { 10, 10 };
        using var view = Chart(new BarSeries { ItemsSource = values });
        view.MultiSelectEnabled = true;
        view.OnAttached();
        using var first = view.Paint(360, 240);
        Tap(view, 0, 0);
        Tap(view, 0, 1);

        // Act
        values.Insert(0, 20);
        using var second = view.Paint(360, 240);

        // Assert
        Assert.Equal([1, 2], view.SelectedPoints.GetIndexes());
    }

    [Fact]
    public void EqualItemsOfANewListTakeDifferentPositions()
    {
        // Arrange
        using var view = Chart(new BarSeries { ItemsSource = new List<double> { 10, 10, 10 } });
        view.MultiSelectEnabled = true;
        using var bitmap = view.Paint(360, 240);
        Tap(view, 0, 1);
        Tap(view, 0, 2);

        // Act
        view.SelectedItems = [new ChartSelection(null, 10d), new ChartSelection(null, 99d), new ChartSelection(null, 10d)];

        // Assert
        Assert.Equal([1, 2], view.SelectedPoints.GetIndexes());
    }

    [Fact]
    public void ValueRemovedFromTheEndIsNoLongerSelected()
    {
        // Arrange
        var values = new ObservableCollection<double> { 10, 20, 30 };
        using var view = Chart(new BarSeries { ItemsSource = values });
        view.OnAttached();
        using var first = view.Paint(360, 240);
        Tap(view, 0, 2);

        // Act
        values.RemoveAt(2);
        using var second = view.Paint(360, 240);

        // Assert
        Assert.Empty(view.SelectedItems);
    }

    [Fact]
    public void OnlyTheFirstItemIsUsedWhileMultiSelectIsOff()
    {
        // Arrange
        var series = new BarSeries { ItemsSource = Entries(10, 20, 30) };
        using var view = Chart(series);
        TestDispatcher.Current.RunPending();

        // Act
        view.SelectedItems = [series.At(2), series.At(0)];

        // Assert
        Assert.Equal([2], view.SelectedPoints.GetIndexes());
        Assert.Equal(2, view.SelectedItems.Count);

        // Act
        view.MultiSelectEnabled = true;

        // Assert
        Assert.Equal([2, 0], view.SelectedPoints.GetIndexes());

        // Act
        view.MultiSelectEnabled = false;

        // Assert
        Assert.Equal([2], view.SelectedPoints.GetIndexes());
        Assert.Equal([series.At(2)], view.SelectedItems);
    }

    [Fact]
    public void SelectedItemSelectsOnlyThatItem()
    {
        // Arrange
        var series = new BarSeries { ItemsSource = Entries(10, 20, 30) };
        using var view = Chart(series);
        view.MultiSelectEnabled = true;
        TestDispatcher.Current.RunPending();
        view.SelectedItems = [series.At(0), series.At(2)];

        // Act
        view.SelectedItem = series.At(2).Item;

        // Assert
        Assert.Equal([series.At(2)], view.SelectedItems);

        // Act
        view.SelectedItems = null!;

        // Assert
        Assert.Empty(view.SelectedItems);
        Assert.Null(view.SelectedItem);
    }

    [Fact]
    public void ModeChangeKeepsThePointAndUpdatesTheSeries()
    {
        // Arrange
        var entries = Entries(10, 20);
        var second = new BarSeries { ItemsSource = entries };
        using var view = Chart(new BarSeries { ItemsSource = entries }, second);
        TestDispatcher.Current.RunPending();
        view.SelectedItems = [second.At(1)];
        var events = Record(view);

        // Act
        view.SelectionMode = ChartSelectionMode.Category;

        // Assert
        Assert.Null(Assert.Single(view.SelectedItems).Series);
        Assert.True(view.SelectedPoints.IsCategory);

        // Act
        view.SelectionMode = ChartSelectionMode.Item;

        // Assert
        Assert.Equal([second.At(1)], view.SelectedItems);
        Assert.Empty(events);
    }

    [Fact]
    public void SelectedItemIsBoundToATypedProperty()
    {
        // Arrange
        var entries = Entries(10, 20, 30);
        var model = new SelectionModel();
        using var view = Chart(new BarSeries { ItemsSource = entries });
        view.BindingContext = model;
        view.SetBinding(ClamChartView.SelectedItemProperty, static (SelectionModel x) => x.Selected, BindingMode.TwoWay);
        using var bitmap = view.Paint(360, 240);

        // Act
        Tap(view, 0, 1);

        // Assert
        Assert.Same(entries[1], model.Selected);

        // Act
        model.Selected = entries[2];

        // Assert
        Assert.Equal([2], view.SelectedPoints.GetIndexes());

        // Act
        model.Selected = null;

        // Assert
        Assert.Empty(view.SelectedItems);
    }

    [Fact]
    public void CopiedListFromTheViewModelKeepsTheEqualItems()
    {
        // Arrange
        var values = new List<double> { 10, 20, 10 };
        var model = new SelectionModel();
        using var view = Chart(new BarSeries { ItemsSource = values });
        view.MultiSelectEnabled = true;
        view.BindingContext = model;
        view.SetBinding(ClamChartView.SelectedItemsProperty, static (SelectionModel x) => x.Items, BindingMode.TwoWay);
        using var bitmap = view.Paint(360, 240);
        Tap(view, 0, 2);
        Tap(view, 0, 0);
        var events = Record(view);

        // Act
        model.Items = [.. model.Items];

        // Assert
        Assert.Equal([2, 0], view.SelectedPoints.GetIndexes());
        Assert.Empty(events);
    }

    [Fact]
    public void ListLimitedByTheViewModelIsApplied()
    {
        // Arrange
        var series = new BarSeries { ItemsSource = Entries(10, 20, 30) };
        var model = new SelectionModel { Limit = 2 };
        using var view = Chart(series);
        view.MultiSelectEnabled = true;
        view.BindingContext = model;
        view.SetBinding(ClamChartView.SelectedItemsProperty, static (SelectionModel x) => x.Items, BindingMode.TwoWay);
        using var bitmap = view.Paint(360, 240);

        // Act
        Tap(view, 0, 0);
        Tap(view, 0, 1);
        Tap(view, 0, 2);

        // Assert
        Assert.Equal([series.At(1), series.At(2)], model.Items);
        Assert.Equal([series.At(1), series.At(2)], view.SelectedItems);
        Assert.Equal([1, 2], view.SelectedPoints.GetIndexes());
        Assert.Same(series.At(1).Item, view.SelectedItem);
    }

    [Fact]
    public void SelectionRefusedByTheViewModelIsNotShown()
    {
        // Arrange
        var entries = Entries(10, 20, 30);
        var model = new SelectionModel { Refused = entries[1] };
        using var view = Chart(new BarSeries { ItemsSource = entries });
        view.BindingContext = model;
        view.SetBinding(ClamChartView.SelectedItemProperty, static (SelectionModel x) => x.Selected, BindingMode.TwoWay);
        using var bitmap = view.Paint(360, 240);
        var events = Record(view);

        // Act
        Tap(view, 0, 1);

        // Assert
        Assert.Empty(events);
        Assert.Null(view.SelectedItem);
        Assert.Empty(view.SelectedItems);
        Assert.Equal(0, view.SelectedPoints.Count);

        // Act
        Tap(view, 0, 2);

        // Assert
        Assert.Single(events);
        Assert.Same(entries[2], model.Selected);
        Assert.Equal([2], view.SelectedPoints.GetIndexes());
    }

    private static TestClamChartView Chart(params ChartSeries[] series)
    {
        var view = new TestClamChartView { SelectionMode = ChartSelectionMode.Item };
        foreach (var item in series)
        {
            view.Series.Add(item);
        }

        return view;
    }

    private static List<ChartEntry> Entries(params double[] values) =>
        [.. values.Select(static (value, index) => new ChartEntry($"C{index}", value))];

    private static List<ChartSelectionChangedEventArgs> Record(ClamChartView view)
    {
        var events = new List<ChartSelectionChangedEventArgs>();
        view.SelectionChanged += (_, e) => events.Add(e);
        return events;
    }

    private static void Tap(TestClamChartView view, int seriesIndex, int index)
    {
        var layout = view.ChartLayout;
        var geometry = layout.Geometries[seriesIndex];
        var (from, to) = geometry.GetBarRange(geometry.X[index]);
        var x = layout.XAxis.ToPixel((from + to) / 2);
        Tap(view, new Point(x, layout.YAxis.ToPixel((geometry.Start[index] + geometry.End[index]) / 2)));
    }

    private static void Tap(TestClamChartView view, Point point)
    {
        view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
        view.HandleTouch(1, SKTouchAction.Released, point, 10);
    }

    internal sealed class SelectionModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Limit { get; init; } = Int32.MaxValue;

        public ChartEntry? Refused { get; init; }

        public ChartEntry? Selected
        {
            get;
            set
            {
                field = ReferenceEquals(value, Refused) ? null : value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
            }
        }

        public IReadOnlyList<ChartSelection> Items
        {
            get;
            set
            {
                field = value.Count > Limit ? [.. value.Skip(value.Count - Limit)] : value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Items)));
            }
        } = [];
    }
}
