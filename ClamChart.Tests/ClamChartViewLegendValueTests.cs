namespace ClamChart.Tests;

using System.Globalization;

using ClamChart.Layout;

using static ClamChart.Tests.TestChartPixels;

public sealed class ClamChartViewLegendValueTests
{
    private const ChartLegendValues All = ChartLegendValues.Last | ChartLegendValues.First | ChartLegendValues.Min | ChartLegendValues.Max | ChartLegendValues.Mean | ChartLegendValues.Total | ChartLegendValues.Count | ChartLegendValues.Range | ChartLegendValues.Difference;

    [Fact]
    public void TheTableHasAColumnForEveryValue()
    {
        // Arrange
        using var view = Chart(ChartLegendMode.Table, All, new LineSeries { Title = "A", ItemsSource = new List<double> { 4, -2, Double.NaN, 9, 1 } }, new LineSeries { Title = "B", ItemsSource = new List<double> { Double.NaN } });

        // Act
        using var bitmap = view.Paint(900, 300);

        // Assert
        Assert.Equal(["Name", "Last *", "First *", "Min", "Max", "Mean", "Total", "Count", "Range", "Difference", "1", "4", "-2", "9", "3", "12", "4", "11", "-3"], view.ChartLayout.Legend.Cells.Select(static x => x.Text));
        Assert.Equal(2, view.ChartLayout.Legend.Items.Count);
    }

    [Fact]
    public void TheCountIsAWholeNumberWithoutTheFormatOfTheValues()
    {
        // Arrange
        using var view = Chart(ChartLegendMode.Table, ChartLegendValues.Max | ChartLegendValues.Count, new LineSeries { Title = "A", ItemsSource = Enumerable.Repeat(5d, 1234).ToList(), ValueFormat = "{0:0.0} kW" });

        // Act
        using var bitmap = view.Paint(600, 300);

        // Assert
        Assert.Equal(["Name", "Max", "Count", "5.0 kW", "1,234"], view.ChartLayout.Legend.Cells.Select(static x => x.Text));
    }

    [Fact]
    public void OnlyThePointsInViewAreCounted()
    {
        // Arrange
        using var view = Chart(ChartLegendMode.Table, ChartLegendValues.First | ChartLegendValues.Total | ChartLegendValues.Count, new LineSeries { Title = "A", ItemsSource = new List<ChartPoint> { new(0, 1), new(1, 2), new(2, 3), new(3, 4) } });
        view.XAxis = new NumericAxis { Minimum = 1, Maximum = 2 };

        // Act
        using var bitmap = view.Paint(600, 300);

        // Assert
        Assert.Equal(["2", "5", "2"], view.ChartLayout.Legend.Cells.Skip(4).Select(static x => x.Text));
    }

    [Fact]
    public void ARangeIsCountedByItsHighValue()
    {
        // Arrange
        using var view = Chart(ChartLegendMode.Table, ChartLegendValues.Min | ChartLegendValues.Max | ChartLegendValues.Count, new RangeAreaSeries { Title = "A", ItemsSource = new List<ChartEntry> { new("C0", 25, Target: 12), new("C1", 8, Target: 18), new("C2", 40) }, LowSelector = static x => ((ChartEntry)x).Target });

        // Act
        using var bitmap = view.Paint(600, 300);

        // Assert
        Assert.Equal(["18", "25", "2"], view.ChartLayout.Legend.Cells.Skip(4).Select(static x => x.Text));
    }

    [Theory]
    [InlineData(ChartLegendSortKey.First, ChartLegendValues.First, new[] { 2, 1, 0 })]
    [InlineData(ChartLegendSortKey.Total, ChartLegendValues.Total, new[] { 0, 2, 1 })]
    [InlineData(ChartLegendSortKey.Count, ChartLegendValues.Count, new[] { 0, 1, 2 })]
    [InlineData(ChartLegendSortKey.Range, ChartLegendValues.Range, new[] { 1, 0, 2 })]
    [InlineData(ChartLegendSortKey.Difference, ChartLegendValues.Difference, new[] { 0, 2, 1 })]
    public void TheTableIsSortedByTheNewValues(ChartLegendSortKey key, ChartLegendValues values, int[] expected)
    {
        // Arrange
        using var view = Chart(
            ChartLegendMode.Table,
            values,
            new LineSeries { Title = "A", ItemsSource = new List<double> { 1, 5, 6 } },
            new LineSeries { Title = "B", ItemsSource = new List<double> { 7, 0 } },
            new LineSeries { Title = "C", ItemsSource = new List<double> { 8 } });
        view.LegendSortBy = key;
        view.LegendSortMode = ChartSortMode.Descending;

        // Act
        using var bitmap = view.Paint(600, 300);

        // Assert
        Assert.Equal(expected, view.ChartLayout.Legend.Items.Select(static x => x.SeriesIndex));
    }

    [Fact]
    public void TheListWritesTheValuesAfterTheName()
    {
        // Arrange
        using var view = Chart(ChartLegendMode.List, ChartLegendValues.Last | ChartLegendValues.Max, new LineSeries { Title = "A", ItemsSource = new List<double> { 4, 9, 1 } }, new LineSeries { Title = "B", ItemsSource = new List<double> { Double.NaN } });

        // Act
        using var bitmap = view.Paint(600, 300);

        // Assert
        var legend = view.ChartLayout.Legend;
        Assert.False(legend.IsTable);
        Assert.Equal([(0, "Last *: 1"), (0, "Max: 9")], legend.Cells.Select(static x => (x.Row, x.Text)));
        Assert.Equal(legend.Items[0].Text.Right + LegendLayout.ValueGap, legend.Cells[0].Bounds.X, 6);
        Assert.Equal(legend.Cells[0].Bounds.Right + LegendLayout.ValueGap, legend.Cells[1].Bounds.X, 6);
        Assert.Equal(legend.Cells[1].Bounds.Right, legend.Items[0].Bounds.Right, 6);
        Assert.Equal(legend.Items[1].Text.Right, legend.Items[1].Bounds.Right, 6);
        Assert.All(legend.Cells, x => Assert.True(CountPixels(bitmap, x.Bounds.X, x.Bounds.Y, x.Bounds.Width, x.Bounds.Height, static c => c.Alpha > 0) > 20));
    }

    [Fact]
    public void WithoutValuesTheListHasNoCells()
    {
        // Arrange
        using var view = Chart(ChartLegendMode.List, ChartLegendValues.None, new LineSeries { Title = "A", ItemsSource = new List<double> { 4, 9, 1 } });

        // Act
        using var bitmap = view.Paint(600, 300);

        // Assert
        Assert.Empty(view.ChartLayout.Legend.Cells);
        Assert.Single(view.ChartLayout.Legend.Items);
    }

    [Fact]
    public void AHiddenSeriesDimsItsValues()
    {
        // Arrange
        var series = new LineSeries { Title = "A", ItemsSource = new List<double> { 4, 9, 1 } };
        using var view = Chart(ChartLegendMode.List, ChartLegendValues.Max, series, new LineSeries { Title = "B", ItemsSource = new List<double> { 4 } });
        view.SecondaryTextColor = Colors.Red;
        view.MutedTextColor = Colors.Blue;
        view.AnimationEnabled = false;

        // Act
        using var shown = view.Paint(600, 300);
        series.IsVisible = false;
        using var hidden = view.Paint(600, 300);

        // Assert
        var bounds = view.ChartLayout.Legend.Cells[0].Bounds;
        Assert.True(CountPixels(shown, bounds.X, bounds.Y, bounds.Width, bounds.Height, static c => (c.Red > 200) && (c.Blue < 50)) > 10);
        Assert.Equal(0, CountPixels(hidden, bounds.X, bounds.Y, bounds.Width, bounds.Height, static c => (c.Red > 100)));
        Assert.True(CountPixels(hidden, bounds.X, bounds.Y, bounds.Width, bounds.Height, static c => (c.Blue > 200) && (c.Red < 50)) > 10);
    }

    [Fact]
    public void ManyValuesWrapInsideTheView()
    {
        // Arrange
        using var view = Chart(ChartLegendMode.List, All, new LineSeries { Title = "Temperature", ItemsSource = new List<double> { 1234, 9876, 5432 } }, new LineSeries { Title = "Humidity", ItemsSource = new List<double> { 1234, 9876, 5432 } });

        // Act
        using var bitmap = view.Paint(360, 400);

        // Assert
        var legend = view.ChartLayout.Legend;
        Assert.Equal(2, legend.Items.Count);
        Assert.Equal(18, legend.Cells.Count);
        Assert.All(legend.Cells, x => Assert.InRange(x.Bounds.Right, 0, legend.Bounds.Right));
        Assert.All(legend.Cells, x => Assert.True((x.Bounds.Y >= legend.Items[x.Row].Bounds.Y) && (x.Bounds.Bottom <= legend.Items[x.Row].Bounds.Bottom + 0.01)));
        Assert.True(legend.Items[1].Bounds.Y >= legend.Items[0].Bounds.Bottom);
        Assert.Equal(legend.Bounds.Bottom, legend.Items[1].Bounds.Bottom, 6);
        Assert.True(view.ChartLayout.XAxis.Labels[0].Bounds.Bottom < legend.Bounds.Y);
    }

    [Fact]
    public void ASeriesAfterWrappedValuesStartsANewRow()
    {
        // Arrange
        var series = new LineSeries { ItemsSource = new List<double> { 1234 } };
        using var view = Chart(ChartLegendMode.List, ChartLegendValues.Last | ChartLegendValues.Max, series, new LineSeries { Title = "B", ItemsSource = new List<double> { Double.NaN } });
        var room = 0;
        for (var length = 1; length < 60; length++)
        {
            // Act
            series.Title = new string('n', length);
            using var bitmap = view.Paint(360, 400);

            // Assert
            var legend = view.ChartLayout.Legend;
            Assert.Equal(2, legend.Items.Count);
            if (legend.Cells[1].Bounds.Y > legend.Cells[0].Bounds.Y)
            {
                room += legend.Items[0].Bounds.Right + LegendLayout.ItemGap + legend.Items[1].Bounds.Width < legend.Bounds.Right ? 1 : 0;
                Assert.True(legend.Items[1].Bounds.Y >= legend.Items[0].Bounds.Bottom);
            }
        }

        Assert.True(room > 0);
    }

    [Theory]
    [InlineData(ChartLegendPosition.Bottom, 200, 200)]
    [InlineData(ChartLegendPosition.Bottom, 360, 200)]
    [InlineData(ChartLegendPosition.Right, 560, 200)]
    [InlineData(ChartLegendPosition.Right, 560, 110)]
    public void ASeriesThatDoesNotFitLeavesNoValues(ChartLegendPosition position, double width, double legendWidth)
    {
        // Arrange
        using var view = Chart(ChartLegendMode.List, ChartLegendValues.Last | ChartLegendValues.Max, Enumerable.Range(0, 8).Select(static x => (ChartSeries)new LineSeries { Title = $"S{x}", ItemsSource = new List<double> { 1234, 5678 } }).ToArray());
        view.LegendPosition = position;
        view.LegendWidth = legendWidth;
        var cut = 0;
        foreach (var height in Enumerable.Range(0, 30).Select(static x => 130 + (x * 3)))
        {
            // Act
            using var bitmap = view.Paint(width, height);

            // Assert
            var legend = view.ChartLayout.Legend;
            cut += legend.OverflowCount > 0 ? 1 : 0;
            Assert.Equal(legend.Items.Count * 2, legend.Cells.Count);
            Assert.All(legend.Cells, x => Assert.False(Overlaps(x.Bounds, legend.OverflowBounds)));
        }

        Assert.True(cut > 0);
    }

    [Fact]
    public void ATapOnAWrappedValueTogglesTheSeries()
    {
        // Arrange
        using var view = Chart(ChartLegendMode.List, All, new LineSeries { Title = "A", ItemsSource = new List<double> { 1234 } }, new LineSeries { Title = "B", ItemsSource = new List<double> { 1234 } });
        view.LegendToggleEnabled = true;
        using var bitmap = view.Paint(360, 400);
        var bounds = view.ChartLayout.Legend.Cells[8].Bounds;
        var point = new Point(bounds.CenterX, bounds.CenterY);

        // Act
        view.HandleTouch(1, SkiaSharp.Views.Maui.SKTouchAction.Pressed, point, 0);
        view.HandleTouch(1, SkiaSharp.Views.Maui.SKTouchAction.Released, point, 10);

        // Assert
        Assert.False(view.Series[0].IsVisible);
        Assert.True(view.Series[1].IsVisible);
    }

    [Theory]
    [InlineData(ChartLegendPosition.Left)]
    [InlineData(ChartLegendPosition.Right)]
    public void ASideListPutsTheValuesUnderTheNamesBeforeItIsHidden(ChartLegendPosition position)
    {
        // Arrange
        using var view = Chart(ChartLegendMode.List, ChartLegendValues.Last | ChartLegendValues.Max, new LineSeries { Title = "Tokyo", ItemsSource = new List<double> { 12, 56 } }, new LineSeries { Title = "Osaka", ItemsSource = new List<double> { 12, 56 } });
        view.LegendPosition = position;
        view.Density = ChartDensity.Full;
        var rows = new List<int>();
        for (var width = 600; width >= 120; width -= 10)
        {
            // Act
            using var bitmap = view.Paint(width, 240);

            // Assert
            var legend = view.ChartLayout.Legend;
            var plot = view.ChartLayout.PlotBounds;
            rows.Add(legend.IsVisible ? legend.Cells.Select(static x => x.Bounds.Y).Distinct().Count() : 0);
            Assert.True(!legend.IsVisible || (plot.Width >= (legend.Bounds.Width * 2) - 0.001));
            Assert.All(legend.Cells, x => Assert.True((x.Bounds.X >= legend.Bounds.X) && (x.Bounds.Right <= legend.Bounds.Right + 0.001)));
        }

        Assert.Equal([2, 4, 0], rows.Distinct());
    }

    [Fact]
    public void ASideTableThatDoesNotFitIsHidden()
    {
        // Arrange
        using var view = Chart(ChartLegendMode.Table, ChartLegendValues.Last, new LineSeries { Title = "A", ItemsSource = new List<double> { 12, 56 } });
        view.LegendPosition = ChartLegendPosition.Right;
        view.LegendWidth = 150;
        view.Density = ChartDensity.Full;

        // Act
        using var wide = view.Paint(600, 240);
        var shown = view.ChartLayout.Legend.Bounds.Width;
        using var narrow = view.Paint(400, 240);

        // Assert
        Assert.Equal(150, shown);
        Assert.False(view.ChartLayout.Legend.IsVisible);
        Assert.Equal(392, view.ChartLayout.PlotBounds.Right, 6);
    }

    private static bool Overlaps(ChartRect bounds, ChartRect other) =>
        (bounds.X < other.Right - 0.01) && (other.X < bounds.Right - 0.01) && (bounds.Y < other.Bottom - 0.01) && (other.Y < bounds.Bottom - 0.01);

    private static TestClamChartView Chart(ChartLegendMode mode, ChartLegendValues values, params ChartSeries[] series)
    {
        var view = new TestClamChartView { LegendVisible = true, LegendMode = mode, LegendValues = values, Culture = CultureInfo.InvariantCulture };
        foreach (var item in series)
        {
            view.Series.Add(item);
        }

        return view;
    }
}
