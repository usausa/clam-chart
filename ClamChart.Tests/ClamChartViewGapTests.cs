namespace ClamChart.Tests;

using SkiaSharp;
using SkiaSharp.Views.Maui;

[Collection(nameof(ClamChartSettings))]
public sealed class ClamChartViewGapTests
{
    private const string DataAnimation = "ClamChartViewData";

    private const float Scale = 2;

    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALineBreaksAtMissingValuesUnlessItConnectsThem(bool connects)
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = new List<double> { 5, 5, Double.NaN, Double.NaN, 5, 5 }, ConnectNulls = connects });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(IsDrawn(view, bitmap, 0.5));
        Assert.Equal(connects, IsDrawn(view, bitmap, 2.5));
        Assert.True(IsDrawn(view, bitmap, 4.5));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheFillOfAnAreaIsConnectedLikeItsLine(bool connects)
    {
        // Arrange
        using var view = Chart(new AreaSeries { ItemsSource = new List<double> { 5, 5, Double.NaN, 5, 5 }, FillOpacity = 1, ConnectNulls = connects });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(IsDrawn(view, bitmap, 0.5, 2));
        Assert.Equal(connects, IsDrawn(view, bitmap, 2, 2));
    }

    [Fact]
    public void ALineBreaksWhereItsPointsAreFartherApartThanTheMaximum()
    {
        // Arrange
        using var view = Times(new LineSeries { MaxGap = TimeSpan.FromSeconds(10) }, (0, 5), (10, 5), (21, 5), (22, 5), (32, 5));

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(IsDrawn(view, bitmap, Second(5)));
        Assert.False(IsDrawn(view, bitmap, Second(15.5)));
        Assert.True(IsDrawn(view, bitmap, Second(27)));
    }

    [Fact]
    public void MissingValuesAreConnectedOnlyWithinTheMaximumGap()
    {
        // Arrange
        using var view = Times(new LineSeries { ConnectNulls = true, MaxGap = TimeSpan.FromSeconds(10) }, (0, 5), (5, Double.NaN), (10, 5), (15, Double.NaN), (21, 5), (22, 5));

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(IsDrawn(view, bitmap, Second(4)));
        Assert.False(IsDrawn(view, bitmap, Second(15)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AMaximumThatIsNotPositiveDoesNothing(int seconds)
    {
        // Arrange
        using var view = Times(new LineSeries { MaxGap = TimeSpan.FromSeconds(seconds) }, (0, 5), (10, 5));

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(IsDrawn(view, bitmap, Second(5)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyMissingValuesBreakALineThatIsNotOnATimeAxis(bool category)
    {
        // Arrange
        using var view = Chart(new LineSeries
        {
            MaxGap = TimeSpan.FromTicks(1),
            ConnectNulls = true,
            ItemsSource = category ? new List<ChartEntry> { new("A", 5), new("B", Double.NaN), new("C", 5) } : new List<ChartPoint> { new(0, 5), new(1, Double.NaN), new(200, 5) }
        });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(IsDrawn(view, bitmap, category ? 1.5 : 100));
    }

    [Theory]
    [InlineData(false, false, 255, 0)]
    [InlineData(true, false, 0, 0)]
    [InlineData(false, true, 255, 255)]
    [InlineData(true, true, 0, 255)]
    public void OnlyPointsLeftAloneAreMarked(bool connects, bool limited, int middle, int last)
    {
        // Arrange
        var points = Enumerable.Range(0, 400).Select(static i => ((double)(i == 399 ? 430 : i), i is 100 or 102 ? Double.NaN : 5d)).ToArray();
        using var view = Times(new LineSeries { ConnectNulls = connects, MaxGap = limited ? TimeSpan.FromSeconds(10) : null, Color = Colors.Lime, MarkerSize = 12 }, points);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(middle, GetPixel(view, bitmap, Second(101), 5, 4).Alpha);
        Assert.Equal(last, GetPixel(view, bitmap, Second(430), 5, 4).Alpha);
    }

    [Theory]
    [InlineData(60, 30, 7_777)]
    [InlineData(400, 300, 7_777)]
    [InlineData(400, 300, 7_790)]
    public void ADenseLineIsCutWhereItsPointsAreFarApart(int gap, int maximum, int index)
    {
        // Arrange
        var points = Enumerable.Range(0, 20_000).Select(i => ((double)(i + (i >= index ? gap : 0)), 5d)).ToArray();
        using var view = Times(new LineSeries { MaxGap = TimeSpan.FromSeconds(maximum), Thickness = 1 }, points);
        view.XAxis = new DateTimeAxis { Minimum = Start.AddSeconds(index - 1000), Maximum = Start.AddSeconds(index + 1000), GridLinesVisible = false };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(IsDrawn(view, bitmap, Second(index - 100)));
        Assert.False(IsDrawn(view, bitmap, Second(index + (gap * 0.5) - 0.5)));
        Assert.True(IsDrawn(view, bitmap, Second(index + gap + 100)));
    }

    [Fact]
    public void ADenseLineConnectsEveryMissingValue()
    {
        // Arrange
        var values = Enumerable.Range(0, 20_000).Select(static i => (i % 3) == 1 ? Double.NaN : 5d).ToList();
        using var view = Chart(new LineSeries { ItemsSource = values, ConnectNulls = true });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var y = (int)(layout.YAxis.ToPixel(5) * Scale);
        for (var x = (int)Math.Ceiling(layout.PlotBounds.X * Scale) + 2; x < (int)(layout.PlotBounds.Right * Scale) - 2; x++)
        {
            Assert.True(bitmap.GetPixel(x, y).Alpha > 0, $"{x}");
        }
    }

    [Theory]
    [InlineData(ChartDownsampling.None)]
    [InlineData(ChartDownsampling.Auto)]
    public void AConnectionThatCrossesAFixedRangeIsDrawn(ChartDownsampling downsampling)
    {
        // Arrange
        var values = Enumerable.Range(0, 400).Select(static i => i is (>= 100 and <= 200) or (>= 300 and <= 350) ? Double.NaN : 5d).ToList();
        using var view = Chart(new LineSeries { ItemsSource = values, ConnectNulls = true });
        view.Downsampling = downsampling;
        view.XAxis = new NumericAxis { Minimum = 150, Maximum = 320, GridLinesVisible = false };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(IsDrawn(view, bitmap, 152));
        Assert.True(IsDrawn(view, bitmap, 318));
    }

    [Fact]
    public void AStackFollowsTheLineThatConnectsMissingValuesBelowIt()
    {
        // Arrange
        var lower = new AreaSeries { ItemsSource = new List<double> { 2, 4, Double.NaN, 2, 6 }, StackGroup = "S", ConnectNulls = true, Interpolation = ChartLineInterpolation.Smooth, FillOpacity = 1, Thickness = 0, Color = Colors.Red, ShowMarkers = ChartVisibilityMode.Never };
        var upper = new AreaSeries { ItemsSource = new List<double> { 2, 2, Double.NaN, 2, 2 }, StackGroup = "S", ConnectNulls = true, FillOpacity = 1, Thickness = 0, Color = Colors.Red, ShowMarkers = ChartVisibilityMode.Never };
        using var view = Chart(lower, upper);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        for (var x = 0.05; x < 4; x += 0.05)
        {
            var column = (int)(layout.XAxis.ToPixel(x) * Scale);
            var rows = Enumerable.Range((int)Math.Ceiling(layout.PlotBounds.Y * Scale), (int)(layout.PlotBounds.Height * Scale) - 2).Select(y => bitmap.GetPixel(column, y).Alpha > 0).ToArray();
            Assert.DoesNotContain(false, rows.SkipWhile(static filled => !filled));
        }
    }

    [Theory]
    [InlineData(2.4, 1)]
    [InlineData(3.6, 5)]
    public void TappingAConnectionPicksTheNearerPoint(double position, int expected)
    {
        // Arrange
        using var line = Tappable(new LineSeries { ItemsSource = Broken(), ConnectNulls = true });
        using var area = Tappable(new AreaSeries { ItemsSource = Broken(), ConnectNulls = true });
        using var lineBitmap = line.Paint(360, 240);
        using var areaBitmap = area.Paint(360, 240);

        // Act
        Tap(line, position, 5);
        Tap(area, position, 2);

        // Assert
        Assert.Equal(expected, line.GetSelectedIndex());
        Assert.Equal(expected, area.GetSelectedIndex());
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void TappingWhereALineIsCutPicksNothing(bool limited, bool missing)
    {
        // Arrange
        (double, double)[] points = missing ? [(0, 5), (1, 5), (2, Double.NaN), (3, Double.NaN), (4, Double.NaN), (5, 5), (6, 5)] : [(0, 5), (1, 5), (5, 5), (6, 5)];
        using var line = Times(new LineSeries { ConnectNulls = limited, MaxGap = limited ? TimeSpan.FromSeconds(2) : null }, points);
        using var area = Times(new AreaSeries { ConnectNulls = limited, MaxGap = limited ? TimeSpan.FromSeconds(2) : null }, points);
        line.SelectionMode = ChartSelectionMode.Item;
        area.SelectionMode = ChartSelectionMode.Item;
        using var lineBitmap = line.Paint(360, 240);
        using var areaBitmap = area.Paint(360, 240);

        // Act
        Tap(line, Second(3), 5);
        Tap(area, Second(3), 2);

        // Assert
        Assert.Equal(-1, line.GetSelectedIndex());
        Assert.Equal(-1, area.GetSelectedIndex());
    }

    [Fact]
    public void TappingBesideAPointAtACutStillPicksIt()
    {
        // Arrange
        using var view = Times(new LineSeries { MaxGap = TimeSpan.FromSeconds(2) }, (0, 5), (1, 5), (5, 5), (6, 5));
        view.SelectionMode = ChartSelectionMode.Item;
        using var bitmap = view.Paint(360, 240);
        var layout = view.ChartLayout;
        var point = new Point(layout.XAxis.ToPixel(Second(1)) + 15, layout.YAxis.ToPixel(5));

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
        view.HandleTouch(1, SKTouchAction.Released, point, 10);

        // Assert
        Assert.Equal(1, view.GetSelectedIndex());
    }

    [Fact]
    public void ChangingTheOptionsDrawsTheLineAgain()
    {
        // Arrange
        var series = new LineSeries();
        using var view = Times(series, (0, 5), (1, 5), (2, Double.NaN), (3, 5), (4, 5));
        using var before = view.Paint(360, 240);

        // Act
        series.ConnectNulls = true;
        using var connected = view.Paint(360, 240);
        series.MaxGap = TimeSpan.FromSeconds(1);
        using var limited = view.Paint(360, 240);

        // Assert
        Assert.False(IsDrawn(view, before, Second(2)));
        Assert.True(IsDrawn(view, connected, Second(2)));
        Assert.False(IsDrawn(view, limited, Second(2)));
        Assert.True(IsDrawn(view, limited, Second(3.5)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheValueAxisCoversAConnectionThatIsDrawnThroughAFixedRange(bool connects)
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = new List<ChartPoint> { new(0, 0), new(1, Double.NaN), new(4, 5), new(5, 5), new(6, Double.NaN), new(9, 1000) }, ConnectNulls = connects });
        view.XAxis = new NumericAxis { Minimum = 3, Maximum = 7 };
        view.YAxis = new NumericAxis { IncludeZero = false };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(connects, view.ChartLayout.YAxis.Scale.Maximum > 300);
    }

    [Theory]
    [InlineData(6, false)]
    [InlineData(8, true)]
    public void TheValueAxisLeavesOutALineThatIsCutAcrossTheEdge(int gap, bool joined)
    {
        // Arrange
        using var view = Times(new LineSeries { MaxGap = TimeSpan.FromSeconds(gap) }, (4, 5), (5, 6), (12, 1000));
        view.XAxis = new DateTimeAxis { Minimum = Start.AddSeconds(3), Maximum = Start.AddSeconds(8) };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(joined, view.ChartLayout.YAxis.Scale.Maximum > 300);
    }

    [Fact]
    public void ALineThatIsCutAtEveryPointKeepsItsPoints()
    {
        // Arrange
        using var view = Times(new LineSeries { MaxGap = TimeSpan.FromSeconds(1), ShowMarkers = ChartVisibilityMode.Always }, [.. Enumerable.Range(0, 64).Select(static x => (x * 10d, 5d))]);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.All(Enumerable.Range(0, 64), x => Assert.True(IsDrawn(view, bitmap, Second(x * 10))));
    }

    [Fact]
    public void ConnectionsAndCutsStayWhilePointsMove()
    {
        // Arrange
        var (view, driver, points) = Moving(new LineSeries { ConnectNulls = true, MaxGap = TimeSpan.FromSeconds(30) }, (0, 5), (10, Double.NaN), (20, 5), (80, 5), (90, 5));
        using (view)
        {
            // Act
            points[4] = new ChartTimePoint(Start.AddSeconds(95), 5);
            using var start = view.Paint(360, 240);
            driver.Frame(DataAnimation, 0.5);
            using var bitmap = view.Paint(360, 240);

            // Assert
            Assert.True(driver.IsRunning(DataAnimation));
            Assert.True(IsDrawn(view, bitmap, Second(10)));
            Assert.False(IsDrawn(view, bitmap, Second(50)));
            Assert.True(IsDrawn(view, bitmap, Second(85)));
        }
    }

    [Fact]
    public void ANewPointGrowsOutOfThePointItIsConnectedTo()
    {
        // Arrange
        var (view, driver, points) = Moving(new LineSeries { ConnectNulls = true, MaxGap = TimeSpan.FromSeconds(20), ShowMarkers = ChartVisibilityMode.Never }, (0, 5), (5, 5), (10, Double.NaN));
        using (view)
        {
            // Act
            points.Add(new ChartTimePoint(Start.AddSeconds(25), 9));
            using var start = view.Paint(360, 240);
            driver.Frame(DataAnimation, 0.5);
            using var bitmap = view.Paint(360, 240);

            // Assert
            Assert.True(IsDrawn(view, bitmap, Second(10), 6));
            Assert.False(IsDrawn(view, bitmap, Second(20), 8));
        }
    }

    [Fact]
    public void ANewPointBeyondTheGapAppearsInPlace()
    {
        // Arrange
        var (view, driver, points) = Moving(new LineSeries { MaxGap = TimeSpan.FromSeconds(5) }, (0, 5), (5, 5));
        using (view)
        {
            // Act
            points.Add(new ChartTimePoint(Start.AddSeconds(25), 9));
            using var bitmap = view.Paint(360, 240);

            // Assert
            Assert.False(driver.IsRunning(DataAnimation));
            Assert.True(IsDrawn(view, bitmap, Second(25), 9));
        }
    }

    [Fact]
    public void ConnectingDoesNotAllocateWhilePainting()
    {
        // Arrange
        var values = Enumerable.Range(0, 2_000).Select(static i => (i % 7) == 3 ? Double.NaN : i % 50).ToList();
        using var plain = Chart(new AreaSeries { ItemsSource = values });
        using var view = Chart(new AreaSeries { ItemsSource = values, ConnectNulls = true });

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

    private static List<double> Broken() => [5, 5, Double.NaN, Double.NaN, Double.NaN, 5, 5];

    private static double Second(double value) => Start.Ticks + (value * TimeSpan.TicksPerSecond);

    private static TestClamChartView Tappable(ChartSeries series)
    {
        var view = Chart(series);
        view.SelectionMode = ChartSelectionMode.Item;
        return view;
    }

    private static (TestClamChartView View, TestAnimationDriver Driver, ObservableCollection<ChartTimePoint> Points) Moving(LineSeries series, params (double Second, double Value)[] points)
    {
        var source = new ObservableCollection<ChartTimePoint>(points.Select(static x => new ChartTimePoint(Start.AddSeconds(x.Second), x.Value)));
        var view = Times(series);
        series.ItemsSource = source;
        view.XAxis = new DateTimeAxis { GridLinesVisible = false, Minimum = Start, Maximum = Start.AddSeconds(100) };
        view.YAxis = new NumericAxis { GridLinesVisible = false, Minimum = 0, Maximum = 10 };
        view.AnimationEasing = Easing.Linear;
        var driver = new TestAnimationDriver();
        view.AnimationDriver = driver;
        view.OnAttached();
        view.Paint(360, 240).Dispose();
        driver.Finish(DataAnimation);
        view.Paint(360, 240).Dispose();
        return (view, driver, source);
    }

    private static TestClamChartView Times(LineSeries series, params (double Second, double Value)[] points)
    {
        series.ItemsSource = points.Select(static x => new ChartTimePoint(Start.AddSeconds(x.Second), x.Value)).ToList();
        var view = Chart(series);
        view.TimeZone = TimeZoneInfo.Utc;
        view.XAxis = new DateTimeAxis { GridLinesVisible = false };
        return view;
    }

    private static TestClamChartView Chart(params ChartSeries[] series)
    {
        var view = new TestClamChartView { YAxis = new NumericAxis { GridLinesVisible = false }, LegendVisible = false };
        foreach (var item in series)
        {
            view.Series.Add(item);
        }

        return view;
    }

    private static void Tap(TestClamChartView view, double x, double y)
    {
        var layout = view.ChartLayout;
        var point = new Point(layout.XAxis.ToPixel(x), layout.YAxis.ToPixel(y));
        view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
        view.HandleTouch(1, SKTouchAction.Released, point, 10);
    }

    private static bool IsDrawn(TestClamChartView view, SKBitmap bitmap, double x, double y = 5) => GetPixel(view, bitmap, x, y, 0).Alpha > 0;

    private static SKColor GetPixel(TestClamChartView view, SKBitmap bitmap, double x, double y, double above)
    {
        var layout = view.ChartLayout;
        return bitmap.GetPixel((int)(layout.XAxis.ToPixel(x) * Scale), (int)((layout.YAxis.ToPixel(y) - above) * Scale));
    }
}
