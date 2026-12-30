namespace ClamChart.Tests;

using System.Collections.ObjectModel;

using SkiaSharp;

public sealed class ClamChartViewToneTests
{
    private const float Scale = 2;

    private static readonly SKColor Blue = new(0, 0, 255);

    private static readonly SKColor Lime = new(0, 255, 0);

    private static readonly SKColor Red = new(255, 0, 0);

    [Fact]
    public void ValuesBelowTheFirstThresholdAndStepsWithoutAColorKeepTheColorOfTheSeries()
    {
        // Arrange
        using var view = Bars(10, 30, 50);
        view.Series[0].Thresholds = [new() { Value = 20, Color = Colors.Red }, new() { Value = 40 }];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Blue, GetBarPixel(view, bitmap, 0));
        Assert.Equal(Red, GetBarPixel(view, bitmap, 1));
        Assert.Equal(Blue, GetBarPixel(view, bitmap, 2));
    }

    [Fact]
    public void AStepStartsAtItsValueAndTheLastOneOfTheSameValueWins()
    {
        // Arrange
        using var view = Bars(19.9, 20, 40);
        view.Series[0].Thresholds = [new() { Value = 40, Color = Colors.Yellow }, new() { Value = 20, Color = Colors.Lime }, new() { Value = 40, Color = Colors.Red }];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Blue, GetBarPixel(view, bitmap, 0));
        Assert.Equal(Lime, GetBarPixel(view, bitmap, 1));
        Assert.Equal(Red, GetBarPixel(view, bitmap, 2));
    }

    [Fact]
    public void AStepFromNegativeInfinityReplacesTheColorOfTheSeries()
    {
        // Arrange
        using var view = Bars(-10, 30);
        view.Series[0].Thresholds = [new() { Value = 20, Color = Colors.Red }, new() { Value = Double.NegativeInfinity, Color = Colors.Lime }];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Lime, GetBarPixel(view, bitmap, 0));
        Assert.Equal(Red, GetBarPixel(view, bitmap, 1));
    }

    [Fact]
    public void ALineWithAStepFromNegativeInfinityIsPaintedToTheBottom()
    {
        // Arrange
        using var view = Chart(new AreaSeries { ItemsSource = new List<double> { 0, 100 }, Color = Colors.Blue, FillOpacity = 1 });
        view.Series[0].Thresholds = [new() { Value = Double.NegativeInfinity, Color = Colors.Lime }, new() { Value = 50, Color = Colors.Red }];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(0.75);
        Assert.Equal(Lime, GetPixel(bitmap, x, layout.YAxis.ToPixel(20)));
        Assert.Equal(Red, GetPixel(bitmap, x, layout.YAxis.ToPixel(60)));
    }

    [Fact]
    public void LevelsUseTheColorsOfTheStyle()
    {
        // Arrange
        using var view = Bars(10, 30);
        view.GoodColor = Colors.Lime;
        view.CriticalColor = Colors.Red;
        view.Series[0].Thresholds = [new() { Level = ChartThresholdLevel.Good }, new() { Value = 20, Level = ChartThresholdLevel.Critical }];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Lime, GetBarPixel(view, bitmap, 0));
        Assert.Equal(Red, GetBarPixel(view, bitmap, 1));
    }

    [Theory]
    [InlineData(ChartColorBy.Value)]
    [InlineData(ChartColorBy.Last)]
    public void ThresholdsReplaceTheNegativeColor(ChartColorBy colorBy)
    {
        // Arrange
        using var view = Bars(-10, 30);
        ((BarSeries)view.Series[0]).NegativeColor = Colors.Yellow;
        view.Series[0].Thresholds = [new() { Value = 20, Color = Colors.Red }];
        view.Series[0].ColorBy = colorBy;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(colorBy == ChartColorBy.Last ? Red : Blue, GetBarPixel(view, bitmap, 0));
        Assert.Equal(Red, GetBarPixel(view, bitmap, 1));
    }

    [Fact]
    public void ARangeBarTakesTheColorOfItsHighValue()
    {
        // Arrange
        using var view = Chart(new RangeBarSeries { ItemsSource = new List<ChartEntry> { new("A", 60, Target: 10), new("B", 40, Target: 10) }, LowSelector = static x => ((ChartEntry)x).Target, Color = Colors.Blue });
        view.Series[0].Thresholds = Steps(50);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Red, GetBarPixel(view, bitmap, 0));
        Assert.Equal(Lime, GetBarPixel(view, bitmap, 1));
    }

    [Fact]
    public void AStackedBarTakesTheColorOfItsOwnValue()
    {
        // Arrange
        using var view = Chart(
            new BarSeries { ItemsSource = Entries(60, 30), StackGroup = "S", Color = Colors.Blue },
            new BarSeries { ItemsSource = Entries(30, 60), StackGroup = "S", Color = Colors.Blue });
        view.Series[1].Thresholds = Steps(50);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Lime, GetBarPixel(view, bitmap, 0, 1));
        Assert.Equal(Red, GetBarPixel(view, bitmap, 1, 1));
        Assert.Equal(Blue, GetBarPixel(view, bitmap, 0));
    }

    [Fact]
    public void APercentStackIsComparedInPercent()
    {
        // Arrange
        using var bars = Chart(
            new BarSeries { ItemsSource = Entries(1, 3), StackGroup = "S", Color = Colors.Blue },
            new BarSeries { ItemsSource = Entries(3, 1), StackGroup = "S", Color = Colors.Blue });
        using var areas = Chart(
            new AreaSeries { ItemsSource = new List<double> { 1, 1 }, StackGroup = "S", FillOpacity = 1 },
            new AreaSeries { ItemsSource = new List<double> { 3, 3 }, StackGroup = "S", FillOpacity = 1 });
        bars.StackMode = ChartStackMode.Percent;
        areas.StackMode = ChartStackMode.Percent;
        bars.Series[1].Thresholds = Steps(50);
        areas.Series[1].Thresholds = Steps(50);

        // Act
        using var barBitmap = bars.Paint(360, 240);
        using var areaBitmap = areas.Paint(360, 240);

        // Assert
        Assert.Equal(Red, GetBarPixel(bars, barBitmap, 0, 1));
        Assert.Equal(Lime, GetBarPixel(bars, barBitmap, 1, 1));
        var layout = areas.ChartLayout;
        var x = layout.XAxis.ToPixel(0.5);
        Assert.Equal(Lime, GetPixel(areaBitmap, x, layout.YAxis.ToPixel(40)));
        Assert.Equal(Red, GetPixel(areaBitmap, x, layout.YAxis.ToPixel(70)));
    }

    [Fact]
    public void TheLastValueColorsTheWholeSeriesItsLegendAndItsMarkOnTheAxis()
    {
        // Arrange
        using var view = Chart(
            new AreaSeries { Title = "A", ItemsSource = new List<double> { 10, 90, 60 }, Color = Colors.Blue, FillOpacity = 1 },
            new LineSeries { Title = "B", ItemsSource = new List<double> { 1, 2, 3 }, YAxis = ChartAxisTarget.Secondary });
        view.LegendVisible = true;
        view.YAxis = new NumericAxis { Title = "Left", GridLinesVisible = false };
        view.SecondaryYAxis = new NumericAxis { Title = "Right", GridLinesVisible = false };
        view.Series[0].Thresholds = [.. Steps(50), new() { Value = 80, Color = Colors.Yellow }];
        view.Series[0].ColorBy = ChartColorBy.Last;

        // Act
        using var bitmap = view.Paint(360, 280);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(Red, GetPixel(bitmap, layout.XAxis.ToPixel(0.9), layout.YAxis.ToPixel(20)));
        Assert.Equal(Red, GetPixel(bitmap, layout.XAxis.ToPixel(1), layout.YAxis.ToPixel(85)));
        var legend = layout.Legend.Items[0].Marker;
        Assert.Equal(Red, GetPixel(bitmap, legend.CenterX, legend.CenterY));
        var title = Assert.Single(layout.YAxis.TitleMarkers);
        Assert.Equal(Red, GetPixel(bitmap, title.CenterX, title.CenterY));
    }

    [Fact]
    public void TheLegendKeepsTheColorOfTheSeriesWhenItsValuesAreColored()
    {
        // Arrange
        using var view = Chart(new LineSeries { Title = "A", ItemsSource = new List<double> { 10, 60 }, Color = Colors.Blue });
        view.LegendVisible = true;
        view.Series[0].Thresholds = Steps(50);

        // Act
        using var bitmap = view.Paint(360, 280);

        // Assert
        var legend = view.ChartLayout.Legend.Items[0].Marker;
        Assert.Equal(Blue, GetPixel(bitmap, legend.CenterX, legend.CenterY));
    }

    [Theory]
    [InlineData(null, null, 90d, true)]
    [InlineData(null, 1.5, 10d, false)]
    [InlineData(3.5, null, 10d, false)]
    public void TheLastValueIsTheLastOneInTheRange(double? minimum, double? maximum, double last, bool high)
    {
        // Arrange
        var points = new List<ChartPoint> { new(0, 10), new(1, 10), new(2, 90), new(3, 90), new(4, Double.NaN) };
        using var view = Chart(new AreaSeries { ItemsSource = points, Color = Colors.Blue, FillOpacity = 1 });
        view.XAxis = new NumericAxis { Minimum = minimum, Maximum = maximum };
        view.Series[0].Thresholds = [new() { Color = Colors.Lime }, new() { Value = 50, Color = Colors.Red }];
        view.Series[0].ColorBy = ChartColorBy.Last;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var tones = view.ChartLayout.GetTones(0);
        if (minimum is null)
        {
            Assert.Same(view.Series[0].Thresholds[high ? 1 : 0], tones.Last);
            Assert.Equal(high ? Red : Lime, GetPixel(bitmap, view.ChartLayout.XAxis.ToPixel(1), view.ChartLayout.YAxis.ToPixel(last / 20)));
        }
        else
        {
            Assert.Null(tones.Last);
        }
    }

    [Fact]
    public void TheLastValueOfAStackIsItsOwn()
    {
        // Arrange
        using var view = Chart(
            new AreaSeries { ItemsSource = new List<double> { 40, 40 }, StackGroup = "S", FillOpacity = 1 },
            new AreaSeries { ItemsSource = new List<double> { 40, 40 }, StackGroup = "S", FillOpacity = 1 });
        view.Series[1].Thresholds = Steps(50);
        view.Series[1].ColorBy = ChartColorBy.Last;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(Lime, GetPixel(bitmap, layout.XAxis.ToPixel(0.5), layout.YAxis.ToPixel(70)));
    }

    [Fact]
    public void EachPointOfALineTakesTheColorOfItsValue()
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = new List<double> { 20, 80 }, Color = Colors.Blue, ShowMarkers = ChartVisibilityMode.Always, MarkerSize = 12, Thickness = 1 });
        view.Series[0].Thresholds = [new() { Value = 80, Color = Colors.Red }];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(Blue, GetPixel(bitmap, layout.XAxis.ToPixel(0), layout.YAxis.ToPixel(20) - 3));
        Assert.Equal(Red, GetPixel(bitmap, layout.XAxis.ToPixel(1), layout.YAxis.ToPixel(80) + 3));
    }

    [Fact]
    public void ALabelInsideABarIsReadableOnTheColorOfTheBar()
    {
        // Arrange
        using var view = Chart(
            new BarSeries { ItemsSource = Entries(60, 60), StackGroup = "S", Color = Colors.Black },
            new BarSeries { ItemsSource = Entries(60, 60), StackGroup = "S", Color = Colors.Black });
        view.DataLabelsMode = ChartDataLabelsMode.All;
        view.Series[0].Thresholds = [new() { Value = 50, Color = Colors.White }];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(CountBarPixels(view, bitmap, 0, 0, static x => (x.Red < 100) && (x.Alpha == 255)) > 0);
        Assert.True(CountBarPixels(view, bitmap, 0, 1, static x => (x.Red > 200) && (x.Alpha == 255)) > 0);
    }

    [Fact]
    public void ChangingTheThresholdsChangesTheColors()
    {
        // Arrange
        using var view = Bars(30, 60);
        view.AnimationEnabled = false;
        view.Handler = new TestViewHandler(new object());
        using var before = view.Paint(360, 240);
        var threshold = new ChartThreshold { Value = 50, Color = Colors.Red };

        // Act
        view.Series[0].Thresholds.Add(threshold);
        using var added = view.Paint(360, 240);
        threshold.Value = 20;
        using var moved = view.Paint(360, 240);
        view.Series[0].Thresholds = [];
        using var removed = view.Paint(360, 240);
        threshold.Value = 0;

        // Assert
        Assert.Equal(Blue, GetBarPixel(view, before, 1));
        Assert.Equal(Blue, GetBarPixel(view, added, 0));
        Assert.Equal(Red, GetBarPixel(view, added, 1));
        Assert.Equal(Red, GetBarPixel(view, moved, 0));
        Assert.Equal(Blue, GetBarPixel(view, removed, 1));
    }

    [Fact]
    public void ARemovedSeriesStopsWatchingItsThresholds()
    {
        // Arrange
        using var view = Bars(30, 60);
        view.AnimationEnabled = false;
        view.Handler = new TestViewHandler(new object());
        var series = view.Series[0];
        var thresholds = new ObservableCollection<ChartThreshold>();
        series.Thresholds = thresholds;
        using var first = view.Paint(360, 240);

        // Act
        view.Series.Clear();
        using var second = view.Paint(360, 240);
        thresholds.Add(new ChartThreshold { Color = Colors.Red });
        view.Series.Add(series);
        using var third = view.Paint(360, 240);
        thresholds[0].Color = Colors.Lime;
        using var fourth = view.Paint(360, 240);

        // Assert
        Assert.Equal(Red, GetBarPixel(view, third, 0));
        Assert.Equal(Lime, GetBarPixel(view, fourth, 0));
    }

    [Fact]
    public void ThresholdsOfASeriesCannotBeNull()
    {
        // Arrange
        var series = new LineSeries();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => series.Thresholds = null!);
        Assert.Empty(series.Thresholds);
        Assert.Equal(ChartColorBy.Value, series.ColorBy);
    }

    [Fact]
    public void PaintingWithThresholdsDoesNotAllocate()
    {
        // Arrange
        using var plain = Chart(new LineSeries { ItemsSource = Enumerable.Range(0, 200).Select(static x => (double)x).ToList() }, new BarSeries { ItemsSource = Enumerable.Range(0, 200).Select(static x => (double)x).ToList() });
        using var view = Chart(new LineSeries { ItemsSource = Enumerable.Range(0, 200).Select(static x => (double)x).ToList() }, new BarSeries { ItemsSource = Enumerable.Range(0, 200).Select(static x => (double)x).ToList() });
        view.Series[0].Thresholds = Steps(100);
        view.Series[1].Thresholds = Steps(100);
        view.Series[1].ColorBy = ChartColorBy.Last;

        // Act
        var expected = MeasurePaint(plain);
        var allocated = MeasurePaint(view);

        // Assert
        Assert.Equal(expected, allocated);
    }

    private static long MeasurePaint(TestClamChartView view)
    {
        using var bitmap = view.Paint(360, 240);
        using var canvas = new SKCanvas(bitmap);
        return MeasurePaint(view, canvas);
    }

    private static long MeasurePaint(TestClamChartView view, SKCanvas canvas) =>
        ChartAllocation.Measure(() => view.Render(canvas, 360, 240));

    private static List<ChartThreshold> Steps(double value) => [new() { Color = Colors.Lime }, new() { Value = value, Color = Colors.Red }];

    private static List<ChartEntry> Entries(params double[] values) => [.. values.Select(static (x, i) => new ChartEntry($"C{i}", x))];

    private static TestClamChartView Bars(params double[] values) => Chart(new BarSeries { ItemsSource = Entries(values), Color = Colors.Blue });

    private static TestClamChartView Chart(params ChartSeries[] series)
    {
        var view = new TestClamChartView { YAxis = new NumericAxis { GridLinesVisible = false } };
        foreach (var item in series)
        {
            view.Series.Add(item);
        }

        return view;
    }

    private static SKRect GetBar(TestClamChartView view, int index, int seriesIndex)
    {
        var layout = view.ChartLayout;
        var geometry = layout.Geometries[seriesIndex];
        var (from, to) = geometry.GetBarRange(geometry.X[index]);
        return new SKRect((float)layout.XAxis.ToPixel(from), (float)layout.YAxis.ToPixel(Math.Max(geometry.Start[index], geometry.End[index])), (float)layout.XAxis.ToPixel(to), (float)layout.YAxis.ToPixel(Math.Min(geometry.Start[index], geometry.End[index])));
    }

    private static SKColor GetBarPixel(TestClamChartView view, SKBitmap bitmap, int index, int seriesIndex = 0)
    {
        var bar = GetBar(view, index, seriesIndex);
        return GetPixel(bitmap, bar.MidX, bar.MidY);
    }

    private static int CountBarPixels(TestClamChartView view, SKBitmap bitmap, int index, int seriesIndex, Func<SKColor, bool> predicate)
    {
        var bar = GetBar(view, index, seriesIndex);
        var count = 0;
        for (var y = (int)((bar.Top + 3) * Scale); y < (bar.Bottom - 3) * Scale; y++)
        {
            for (var x = (int)((bar.Left + 3) * Scale); x < (bar.Right - 3) * Scale; x++)
            {
                count += predicate(bitmap.GetPixel(x, y)) ? 1 : 0;
            }
        }

        return count;
    }

    private static SKColor GetPixel(SKBitmap bitmap, double x, double y) => bitmap.GetPixel((int)(x * Scale), (int)(y * Scale));
}
