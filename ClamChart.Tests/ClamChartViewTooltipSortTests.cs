namespace ClamChart.Tests;

using System.Collections.ObjectModel;

using SkiaSharp;
using SkiaSharp.Views.Maui;

using static ClamChart.Tests.TestChartPixels;

public sealed class ClamChartViewTooltipSortTests
{
    [Fact]
    public void TheRowsFollowTheSeriesByDefault()
    {
        // Arrange
        using var view = Chart(5, 9, 7);

        // Act
        Track(view);

        // Assert
        Assert.Equal(ChartSortMode.None, view.TooltipSortMode);
        Assert.Equal(["A 5", "B 9", "C 7"], Rows(view));
    }

    [Theory]
    [InlineData(ChartSortMode.Descending, new[] { "B 9", "C 7", "A 5" })]
    [InlineData(ChartSortMode.Ascending, new[] { "A 5", "C 7", "B 9" })]
    public void TheRowsAreSortedByTheirValues(ChartSortMode mode, string[] expected)
    {
        // Arrange
        using var view = Chart(5, 9, 7);
        view.TooltipSortMode = mode;

        // Act
        Track(view);

        // Assert
        Assert.Equal(expected, Rows(view));
    }

    [Theory]
    [InlineData(ChartSortMode.Descending)]
    [InlineData(ChartSortMode.Ascending)]
    public void EqualValuesKeepTheOrderOfTheSeries(ChartSortMode mode)
    {
        // Arrange
        using var view = Chart(5, 5, 5, 5);
        view.TooltipSortMode = mode;

        // Act
        Track(view);

        // Assert
        Assert.Equal(["A 5", "B 5", "C 5", "D 5"], Rows(view));
    }

    [Fact]
    public void ChangingTheModeSortsTheOpenTooltip()
    {
        // Arrange
        using var view = Chart(5, 9, 7);
        Track(view);

        // Act
        view.TooltipSortMode = ChartSortMode.Descending;
        var sorted = Rows(view);
        view.TooltipSortMode = ChartSortMode.None;

        // Assert
        Assert.Equal(["B 9", "C 7", "A 5"], sorted);
        Assert.Equal(["A 5", "B 9", "C 7"], Rows(view));
    }

    [Fact]
    public void HiddenAndMissingSeriesAreLeftOut()
    {
        // Arrange
        using var view = Chart(5, 9, 7, Double.NaN);
        view.Series[1].IsVisible = false;
        view.TooltipSortMode = ChartSortMode.Descending;

        // Act
        Track(view);

        // Assert
        Assert.Equal(["C 7", "A 5"], Rows(view));
    }

    [Fact]
    public void StackedRowsAreSortedByTheirOwnValues()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.TrackballMode = ChartTrackballMode.Touch;
        view.StackMode = ChartStackMode.Percent;
        view.TooltipSortMode = ChartSortMode.Descending;
        view.Series.Add(new AreaSeries { Title = "A", StackGroup = "S", ItemsSource = new List<double> { 30, 30 } });
        view.Series.Add(new AreaSeries { Title = "B", StackGroup = "S", ItemsSource = new List<double> { 10, 10 } });
        view.Series.Add(new AreaSeries { Title = "C", StackGroup = "S", ItemsSource = new List<double> { 20, 20 } });

        // Act
        Track(view);

        // Assert
        Assert.Equal(["A 30", "C 20", "B 10"], Rows(view));
    }

    [Fact]
    public void RowsOfOtherStacksAreSortedByTheShownValues()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.TrackballMode = ChartTrackballMode.Touch;
        view.StackMode = ChartStackMode.Percent;
        view.TooltipSortMode = ChartSortMode.Descending;
        view.Series.Add(new AreaSeries { Title = "A", StackGroup = "S", ItemsSource = new List<double> { 30, 30 } });
        view.Series.Add(new AreaSeries { Title = "B", StackGroup = "S", ItemsSource = new List<double> { 50, 50 } });
        view.Series.Add(new AreaSeries { Title = "C", StackGroup = "T", ItemsSource = new List<double> { 10, 10 } });

        // Act
        Track(view);

        // Assert
        Assert.Equal(["B 50", "A 30", "C 10"], Rows(view));
    }

    [Fact]
    public void ARangeIsSortedByItsHighValue()
    {
        // Arrange
        using var view = Chart(15, 30);
        view.Series.Add(new RangeAreaSeries { Title = "R", ItemsSource = new List<ChartEntry> { new("C0", 1, Target: 20), new("C1", 1, Target: 20) }, LowSelector = static x => ((ChartEntry)x).Target });
        view.TooltipSortMode = ChartSortMode.Descending;

        // Act
        Track(view);

        // Assert
        Assert.Equal(["B 30", "R 1 – 20", "A 15"], Rows(view));
    }

    [Fact]
    public void TheMarksKeepTheColorsOfTheirSeries()
    {
        // Arrange
        using var view = Chart(5, 9);
        view.Series[0].Color = Colors.Red;
        view.Series[1].Color = Colors.Blue;
        view.TooltipSortMode = ChartSortMode.Descending;
        view.TooltipBackground = Colors.White;
        Track(view, 340);

        // Act
        using var bitmap = view.Paint(360, 480);

        // Assert
        var blue = FindTop(bitmap, static c => c == new SKColor(0, 0, 255));
        var red = FindTop(bitmap, static c => c == new SKColor(255, 0, 0));
        Assert.InRange(blue, 0, red - 10);
    }

    [Fact]
    public void NewValuesSortTheOpenTooltipAgain()
    {
        // Arrange
        var items = new ObservableCollection<double> { 5, 5 };
        using var view = Chart(5, 9);
        view.Series[0].ItemsSource = items;
        view.TooltipSortMode = ChartSortMode.Descending;
        view.OnAttached();
        Track(view);
        var before = Rows(view);

        // Act
        items[0] = 50;
        items[1] = 50;
        using var bitmap = view.Paint(360, 480);

        // Assert
        Assert.Equal(["B 9", "A 5"], before);
        Assert.Equal(["A 50", "B 9"], Rows(view));
    }

    [Theory]
    [InlineData(ChartSortMode.None)]
    [InlineData(ChartSortMode.Descending)]
    public void MovingAndDrawingDoNotAllocate(ChartSortMode mode)
    {
        // Arrange
        using var view = Chart(5, 9, 7);
        view.TooltipSortMode = mode;
        Track(view);
        using var plain = Chart(5, 9, 7);
        Track(plain);
        using var first = view.Paint(360, 240);
        using var second = plain.Paint(360, 240);

        // Act
        var moves = MeasureMoves(view);

        // Assert
        Assert.Equal(0, moves);
        Assert.Equal(MeasurePaint(plain), MeasurePaint(view));
    }

    private static long MeasureMoves(TestClamChartView view)
    {
        var time = 100d;
        return ChartAllocation.Measure(() =>
        {
            for (var i = 0; i < 20; i++)
            {
                view.HandleTouch(1, SKTouchAction.Moved, new Point(60 + (i * 12), 60), time++);
            }
        });
    }

    private static double FindTop(SKBitmap bitmap, Func<SKColor, bool> predicate)
    {
        for (var y = 0; y < 400; y++)
        {
            if (CountPixels(bitmap, 0, y, 360, 1, predicate) > 4)
            {
                return y;
            }
        }

        return Double.NaN;
    }

    private static List<string> Rows(TestClamChartView view) =>
        view.TooltipTexts.Select(static x => x.Text).OfType<string>().ToList();

    private static void Track(TestClamChartView view, double y = 60)
    {
        using var bitmap = view.Paint(360, 480);
        view.HandleTouch(1, SKTouchAction.Pressed, new Point(view.ChartLayout.XAxis.ToPixel(0) + 2, y), 0);
        Assert.True(view.IsTracking);
    }

    private static TestClamChartView Chart(params double[] values)
    {
        var view = new TestClamChartView { TrackballMode = ChartTrackballMode.Touch, LegendVisible = false };
        for (var i = 0; i < values.Length; i++)
        {
            view.Series.Add(new LineSeries { Title = ((char)('A' + i)).ToString(), ItemsSource = new List<double> { values[i], values[i] } });
        }

        return view;
    }
}
