namespace ClamChart.Tests;

using SkiaSharp;

using static ClamChart.Tests.TestChartPixels;

public sealed class ClamChartViewFillModeTests
{
    private static readonly SKColor Blue = new(0, 0, 255);

    [Fact]
    public void ASeriesWithoutAFillModeUsesTheModeOfTheChart()
    {
        // Arrange
        var bar = new BarSeries();
        var area = new AreaSeries();

        // Act & Assert
        Assert.Null(bar.FillMode);
        Assert.Null(area.FillMode);
    }

    [Theory]
    [InlineData(ChartFillMode.Solid, null, false)]
    [InlineData(ChartFillMode.Gradient, null, true)]
    [InlineData(ChartFillMode.Solid, ChartFillMode.Gradient, true)]
    [InlineData(ChartFillMode.Gradient, ChartFillMode.Solid, false)]
    public void TheFillModeOfABarOverridesTheModeOfTheChart(ChartFillMode chart, ChartFillMode? series, bool gradient)
    {
        // Arrange
        using var view = Bars(0, 10, 10);
        view.FillMode = chart;
        ((BarSeries)view.Series[0]).FillMode = series;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(gradient, GetAlpha(bitmap, GetX(view, 0), view.ChartLayout.YAxis.ToPixel(0.5)) < 130);
    }

    [Theory]
    [InlineData(ChartFillMode.Solid, null, false)]
    [InlineData(ChartFillMode.Gradient, null, true)]
    [InlineData(ChartFillMode.Solid, ChartFillMode.Gradient, true)]
    [InlineData(ChartFillMode.Gradient, ChartFillMode.Solid, false)]
    public void TheFillModeOfAnAreaOverridesTheModeOfTheChart(ChartFillMode chart, ChartFillMode? series, bool gradient)
    {
        // Arrange
        using var view = Areas(0, 10, 10, 10);
        view.FillMode = chart;
        ((AreaSeries)view.Series[0]).FillMode = series;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(gradient, GetAlpha(bitmap, GetX(view, 0.5), view.ChartLayout.YAxis.ToPixel(0.5)) < 30);
    }

    [Fact]
    public void ChangingTheFillModeOfASeriesRedrawsTheChart()
    {
        // Arrange
        using var view = Bars(0, 10, 10);
        view.AnimationEnabled = false;
        view.Handler = new TestViewHandler(new object());
        using var before = view.Paint(360, 240);

        // Act
        ((BarSeries)view.Series[0]).FillMode = ChartFillMode.Gradient;
        using var after = view.Paint(360, 240);

        // Assert
        var y = view.ChartLayout.YAxis.ToPixel(0.5);
        Assert.Equal(255, GetAlpha(before, GetX(view, 0), y));
        Assert.InRange(GetAlpha(after, GetX(view, 0), y), 95, 120);
    }

    [Fact]
    public void AnAreaIsDeepestAtTheFarthestValueOnEachSideOfTheBaseline()
    {
        // Arrange
        using var view = Areas(-10, 10, 10, 10, -5, -5);
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var axis = view.ChartLayout.YAxis;
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(9)), 210, 240);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(0.5)), 5, 25);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 2.5), axis.ToPixel(-4.5)), 210, 240);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 2.5), axis.ToPixel(-0.5)), 15, 40);
    }

    [Fact]
    public void AnAreaBelowTheBaselineIsDeepestAtItsLowestValue()
    {
        // Arrange
        using var view = Areas(-10, 10, -8, -8);
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var axis = view.ChartLayout.YAxis;
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(-7)), 210, 235);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(-1)), 20, 45);
    }

    [Fact]
    public void AStackedAreaFadesFromTheBaselineOfTheAxis()
    {
        // Arrange
        using var view = Chart(
            new AreaSeries { ItemsSource = new List<double> { 5, 5 }, StackGroup = "S", FillOpacity = 1, Thickness = 0, BaselineValue = 5 },
            new AreaSeries { ItemsSource = new List<double> { 5, 5 }, StackGroup = "S", FillOpacity = 1, Thickness = 0, BaselineValue = 5 });
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 10, GridLinesVisible = false };
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var axis = view.ChartLayout.YAxis;
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(5.5)), 130, 150);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(9.5)), 235, 250);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(1)), 40, 62);
    }

    [Fact]
    public void AnAreaWithABaselineValueFadesToThatValue()
    {
        // Arrange
        using var view = Areas(0, 100, 100, 100, 0, 0);
        ((AreaSeries)view.Series[0]).BaselineValue = 50;
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var axis = view.ChartLayout.YAxis;
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(95)), 215, 240);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(55)), 15, 40);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 2.5), axis.ToPixel(45)), 15, 40);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 2.5), axis.ToPixel(5)), 215, 240);
    }

    [Fact]
    public void OnlyTheVisiblePointsDecideTheDeepestColor()
    {
        // Arrange
        var points = new List<ChartPoint> { new(0, 100), new(1, 100), new(2, 10), new(3, 10), new(4, 10) };
        using var area = Chart(new AreaSeries { ItemsSource = points, Color = Colors.Blue, FillOpacity = 1, Thickness = 0 });
        using var bar = Chart(new BarSeries { ItemsSource = points, Color = Colors.Blue });
        foreach (var view in new[] { area, bar })
        {
            view.XAxis = new NumericAxis { Minimum = 1.5, Maximum = 4.5, GridLinesVisible = false };
            view.YAxis = new NumericAxis { Minimum = 0, Maximum = 10, GridLinesVisible = false };
            view.FillMode = ChartFillMode.Gradient;
        }

        // Act
        using var areaBitmap = area.Paint(360, 240);
        using var barBitmap = bar.Paint(360, 240);

        // Assert
        Assert.InRange(GetAlpha(areaBitmap, GetX(area, 3.5), area.ChartLayout.YAxis.ToPixel(9.5)), 235, 255);
        Assert.InRange(GetAlpha(barBitmap, GetX(bar, 3), bar.ChartLayout.YAxis.ToPixel(9.5)), 240, 255);
    }

    [Theory]
    [InlineData(false, ChartOrientation.Vertical, false)]
    [InlineData(false, ChartOrientation.Vertical, true)]
    [InlineData(false, ChartOrientation.Horizontal, false)]
    [InlineData(true, ChartOrientation.Vertical, false)]
    [InlineData(true, ChartOrientation.Vertical, true)]
    [InlineData(true, ChartOrientation.Horizontal, true)]
    public void AValueBeyondTheAxisIsDeepestAtTheEndOfTheAxis(bool bar, ChartOrientation orientation, bool inversed)
    {
        // Arrange
        using var view = bar ? Bars(-10, 10, 1000, -1000) : Areas(-10, 10, 1000, 1000, -1000, -1000);
        using var expected = bar ? Bars(-10, 10, 10, -10) : Areas(-10, 10, 10, 10, -10, -10);
        foreach (var item in new[] { view, expected })
        {
            item.Orientation = orientation;
            item.YAxis!.IsInversed = inversed;
            item.FillMode = ChartFillMode.Gradient;
        }

        // Act
        using var bitmap = view.Paint(360, 240);
        using var other = expected.Paint(360, 240);

        // Assert
        foreach (var (x, sign) in new[] { (bar ? 0 : 0.5, 1), (bar ? 1 : 2.5, -1) })
        {
            foreach (var value in new[] { 1d, 5, 9 })
            {
                var alpha = GetAlphaAt(bitmap, view, x, value * sign);
                Assert.InRange(alpha - GetAlphaAt(other, expected, x, value * sign), -1, 1);
                Assert.True((value < 9) || (alpha > 220));
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFillWhosePointsAreOutsideTheViewFades(bool bar)
    {
        // Arrange
        ChartSeries series = bar ? new BarSeries() : new AreaSeries { FillOpacity = 1, Thickness = 0 };
        series.ItemsSource = new List<ChartPoint> { new(0, 10), new(4, 10) };
        series.Color = Colors.Blue;
        using var view = Chart(series);
        view.XAxis = new NumericAxis { Minimum = 0.05, Maximum = 3.95, NiceRange = false, GridLinesVisible = false };
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 10, GridLinesVisible = false };
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        foreach (var x in new[] { 0.07, 3.93 })
        {
            Assert.InRange(GetAlphaAt(bitmap, view, x, 9.5), 235, 255);
            Assert.InRange(GetAlphaAt(bitmap, view, x, 0.5), 5, 130);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void APointWithoutAFillInTheViewDoesNotDecideTheDeepestColor(bool bar, bool gap)
    {
        // Arrange
        var points = gap
            ? new List<ChartPoint> { new(0, 100), new(1, Double.NaN), new(2, 10), new(3, 10), new(4, Double.NaN), new(5, 100) }
            : [new(0, 100), new(1, 10), new(2, 10), new(3, 10), new(4, 10), new(5, 100)];
        ChartSeries series = bar ? new BarSeries() : new AreaSeries { FillOpacity = 1, Thickness = 0 };
        series.ItemsSource = points;
        series.Color = Colors.Blue;
        using var view = Chart(series);
        view.XAxis = new NumericAxis { Minimum = gap ? 0.5 : 1.2, Maximum = gap ? 4.5 : 3.8, NiceRange = false, GridLinesVisible = false };
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 100, GridLinesVisible = false };
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.InRange(GetAlphaAt(bitmap, view, bar ? 3 : 2.5, 9), 220, 255);
    }

    [Theory]
    [InlineData(10, 2, 1.1)]
    [InlineData(2, 10, 2.9)]
    [InlineData(-10, -2, 1.1)]
    [InlineData(-2, -10, 2.9)]
    public void AnEndOfALineOutsideTheViewDecidesTheDeepestColor(double first, double second, double x)
    {
        // Arrange
        using var view = Chart(new AreaSeries { ItemsSource = new List<ChartPoint> { new(0, first), new(4, second) }, Color = Colors.Blue, FillOpacity = 1, Thickness = 0 });
        view.XAxis = new NumericAxis { Minimum = 1, Maximum = 3, NiceRange = false, GridLinesVisible = false };
        view.YAxis = new NumericAxis { Minimum = -10, Maximum = 10, GridLinesVisible = false };
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.InRange(GetAlphaAt(bitmap, view, x, first > 0 ? 5 : -5), 115, 140);
    }

    [Fact]
    public void ALineBetweenConnectedPointsDecidesTheDeepestColor()
    {
        // Arrange
        using var view = Chart(new AreaSeries { ItemsSource = new List<ChartPoint> { new(0, 10), new(2, Double.NaN), new(4, 10) }, ConnectNulls = true, Color = Colors.Blue, FillOpacity = 1, Thickness = 0 });
        view.XAxis = new NumericAxis { Minimum = 1, Maximum = 3, NiceRange = false, GridLinesVisible = false };
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 10, GridLinesVisible = false };
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.InRange(GetAlphaAt(bitmap, view, 2, 0.5), 5, 30);
    }

    [Theory]
    [InlineData(20, 40, 30, 22, true)]
    [InlineData(-40, -20, -30, -22, false)]
    public void TheNearestEndOfTheAxisIsTheBaselineWhenZeroIsOutside(double minimum, double maximum, double value, double near, bool positive)
    {
        // Arrange
        using var view = Areas(minimum, maximum, value, value);
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var axis = view.ChartLayout.YAxis;
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(near)), 40, 62);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), axis.ToPixel(positive ? 29 : -29)), 220, 240);
    }

    [Theory]
    [InlineData(0, 20, 10, -1e12)]
    [InlineData(-20, 0, -10, 1e12)]
    public void AValueBeyondTheBaselineAtTheEndOfTheAxisDoesNotChangeTheGradient(double minimum, double maximum, double value, double beyond)
    {
        // Arrange
        using var view = Areas(minimum, maximum, value, value, beyond);
        using var plain = Areas(minimum, maximum, value, value, 0);
        view.FillMode = ChartFillMode.Gradient;
        plain.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);
        using var expected = plain.Paint(360, 240);

        // Assert
        foreach (var ratio in new[] { 0.1, 0.3, 0.5, 0.7, 0.9 })
        {
            var y = view.ChartLayout.YAxis.ToPixel(value * ratio);
            Assert.InRange(GetAlpha(bitmap, GetX(view, 0.5), y) - GetAlpha(expected, GetX(plain, 0.5), y), -1, 1);
        }
    }

    [Fact]
    public void AHorizontalAreaFadesAlongItsValues()
    {
        // Arrange
        using var view = Areas(-10, 10, 10, 10, -10, -10);
        view.Orientation = ChartOrientation.Horizontal;
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var axis = view.ChartLayout.YAxis;
        var y = view.ChartLayout.XAxis.ToPixel(0.5);
        var other = view.ChartLayout.XAxis.ToPixel(2.5);
        Assert.InRange(GetAlpha(bitmap, axis.ToPixel(9), y), 210, 240);
        Assert.InRange(GetAlpha(bitmap, axis.ToPixel(1), y), 15, 40);
        Assert.InRange(GetAlpha(bitmap, axis.ToPixel(-9), other), 210, 240);
    }

    [Fact]
    public void ASingleStepFromNegativeInfinityColorsTheGradient()
    {
        // Arrange
        using var area = Areas(0, 10, 10, 10);
        using var bar = Bars(0, 10, 10);
        foreach (var view in new[] { area, bar })
        {
            view.FillMode = ChartFillMode.Gradient;
            view.Series[0].Thresholds = [new() { Value = Double.NegativeInfinity, Color = Colors.Red }];
        }

        // Act
        using var areaBitmap = area.Paint(360, 240);
        using var barBitmap = bar.Paint(360, 240);

        // Assert
        var high = GetPixel(areaBitmap, GetX(area, 0.5), area.ChartLayout.YAxis.ToPixel(9));
        var low = GetPixel(barBitmap, GetX(bar, 0), bar.ChartLayout.YAxis.ToPixel(0.5));
        Assert.True((high.Red > 250) && (high.Blue == 0) && (high.Alpha is > 210 and < 240));
        Assert.True((low.Red > 250) && (low.Blue == 0) && (low.Alpha is > 95 and < 120));
    }

    [Fact]
    public void AStepAtAValueKeepsTheGradientSolid()
    {
        // Arrange
        using var view = Areas(0, 10, 10, 10);
        view.FillMode = ChartFillMode.Gradient;
        view.Series[0].Thresholds = [new() { Value = 5, Color = Colors.Red }];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Blue, GetPixel(bitmap, GetX(view, 0.5), view.ChartLayout.YAxis.ToPixel(1)));
    }

    [Fact]
    public void ATranslucentBarKeepsItsProportionAtTheBaseline()
    {
        // Arrange
        using var view = Bars(0, 10, 10);
        view.Series[0].Color = Colors.Blue.WithAlpha(0.4f);
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var axis = view.ChartLayout.YAxis;
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0), axis.ToPixel(9.8)), 95, 104);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0), axis.ToPixel(0.2)), 38, 48);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RangeSeriesStaySolid(bool chart)
    {
        // Arrange
        using var view = Chart(new RangeBarSeries { ItemsSource = new List<ChartEntry> { new("A", 10) }, LowSelector = static _ => 2, Color = Colors.Blue });
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 10, GridLinesVisible = false };
        view.FillMode = chart ? ChartFillMode.Gradient : ChartFillMode.Solid;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Blue, GetPixel(bitmap, GetX(view, 0), view.ChartLayout.YAxis.ToPixel(3)));
    }

    [Fact]
    public void AValueAtTheBaselineStaysSolid()
    {
        // Arrange
        using var view = Areas(0, 10, 0, 0);
        ((AreaSeries)view.Series[0]).Thickness = 2;
        view.FillMode = ChartFillMode.Gradient;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Blue, GetPixel(bitmap, GetX(view, 0.5), view.ChartLayout.YAxis.ToPixel(0)));
    }

    [Fact]
    public void PaintingAGradientSeriesDoesNotAllocate()
    {
        // Arrange
        using var plain = Chart(new AreaSeries { ItemsSource = new List<double> { 3, -2, 5 } }, new BarSeries { ItemsSource = new List<double> { 3, -2, 5 } });
        using var view = Chart(new AreaSeries { ItemsSource = new List<double> { 3, -2, 5 }, FillMode = ChartFillMode.Gradient }, new BarSeries { ItemsSource = new List<double> { 3, -2, 5 }, FillMode = ChartFillMode.Gradient });
        using var first = plain.Paint(360, 240);
        using var second = view.Paint(360, 240);

        // Act
        var expected = MeasurePaint(plain);
        var allocated = MeasurePaint(view);

        // Assert
        Assert.Equal(expected, allocated);
    }

    [Theory]
    [InlineData(new[] { 4d, 3d }, true)]
    [InlineData(new[] { 4d }, true)]
    [InlineData(new[] { 0d, 3d }, true)]
    [InlineData(new[] { -4d, Double.NaN, 2d }, true)]
    [InlineData(new double[0], false)]
    [InlineData(new[] { 0d, 0d }, false)]
    [InlineData(new[] { -4d, -3d }, false)]
    [InlineData(new[] { Double.NaN, Double.PositiveInfinity }, false)]
    [InlineData(new[] { 1e300, Double.NegativeInfinity }, false)]
    public void ADashedSeriesHasADashedMarkInTheLegend(double[] pattern, bool dashed)
    {
        // Arrange
        using var view = Lines(pattern);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        foreach (var item in view.ChartLayout.Legend.Items)
        {
            var marker = item.Marker;
            var line = dashed || (item.SeriesIndex == 0);
            Assert.Equal(line ? 12 : 8, marker.Width);
            Assert.Equal(dashed ? 0 : 255, GetAlpha(bitmap, marker.CenterX, marker.CenterY));
            if (dashed)
            {
                Assert.Equal(255, GetAlpha(bitmap, marker.X - 0.5, marker.CenterY));
                Assert.Equal(255, GetAlpha(bitmap, marker.CenterX - 1.5, marker.CenterY));
                Assert.Equal(255, GetAlpha(bitmap, marker.CenterX + 1.5, marker.CenterY));
                Assert.Equal(255, GetAlpha(bitmap, marker.Right + 0.5, marker.CenterY));
            }
        }
    }

    [Theory]
    [InlineData(new[] { 4d, 4d }, true)]
    [InlineData(new[] { 4d, Double.NaN, 1d, 7d }, true)]
    [InlineData(new[] { 4d, Double.NaN }, false)]
    [InlineData(new[] { Double.NaN, Double.PositiveInfinity }, false)]
    public void ALengthThatIsNotFiniteCountsAsZero(double[] pattern, bool gaps)
    {
        // Arrange
        using var view = Lines(pattern);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var plot = view.ChartLayout.PlotBounds;
        var count = CountPixels(bitmap, plot.X + 2, view.ChartLayout.YAxis.ToPixel(5), plot.Width - 4, 0.4, static x => x.Alpha == 0);
        Assert.Equal(gaps, count > 20);
    }

    [Fact]
    public void ChangingTheDashPatternChangesTheMarkInTheLegend()
    {
        // Arrange
        using var view = Lines([]);
        view.AnimationEnabled = false;
        view.Handler = new TestViewHandler(new object());
        using var before = view.Paint(360, 240);
        var solid = view.ChartLayout.Legend.Items[1].Marker.Width;

        // Act
        ((AreaSeries)view.Series[1]).DashPattern = [4, 3];
        using var after = view.Paint(360, 240);

        // Assert
        Assert.Equal(8, solid);
        Assert.Equal(12, view.ChartLayout.Legend.Items[1].Marker.Width);
    }

    private static double GetX(TestClamChartView view, double value) => view.ChartLayout.XAxis.ToPixel(value);

    private static int GetAlphaAt(SKBitmap bitmap, TestClamChartView view, double x, double y)
    {
        var along = GetX(view, x);
        var across = view.ChartLayout.YAxis.ToPixel(y);
        return view.Orientation == ChartOrientation.Vertical ? GetAlpha(bitmap, along, across) : GetAlpha(bitmap, across, along);
    }

    private static TestClamChartView Lines(double[] pattern)
    {
        var view = Chart(
            new LineSeries { Title = "A", ItemsSource = new List<double> { 5, 5 }, Color = Colors.Blue, DashPattern = [.. pattern], ShowMarkers = ChartVisibilityMode.Never },
            new AreaSeries { Title = "B", ItemsSource = new List<double> { 8, 8 }, Color = Colors.Blue, DashPattern = [.. pattern], FillOpacity = 0, ShowMarkers = ChartVisibilityMode.Never });
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 10, GridLinesVisible = false };
        return view;
    }

    private static TestClamChartView Bars(double minimum, double maximum, params double[] values)
    {
        var view = Chart(new BarSeries { ItemsSource = values.Select(static (x, i) => new ChartEntry($"C{i}", x)).ToList(), Color = Colors.Blue });
        view.YAxis = new NumericAxis { Minimum = minimum, Maximum = maximum, GridLinesVisible = false };
        return view;
    }

    private static TestClamChartView Areas(double minimum, double maximum, params double[] values)
    {
        var view = Chart(new AreaSeries { ItemsSource = values.ToList(), Color = Colors.Blue, FillOpacity = 1, Thickness = 0 });
        view.YAxis = new NumericAxis { Minimum = minimum, Maximum = maximum, GridLinesVisible = false };
        return view;
    }

    private static TestClamChartView Chart(params ChartSeries[] series)
    {
        var view = new TestClamChartView();
        foreach (var item in series)
        {
            view.Series.Add(item);
        }

        return view;
    }
}
