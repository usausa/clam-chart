namespace ClamChart.Tests;

using ClamChart.Tests.Data;

using SkiaSharp;
using SkiaSharp.Views.Maui;

public sealed class ClamChartViewRenderingTests
{
    private const float Scale = 2;

    private static readonly SKColor Lime = new(0, 255, 0);

    private static readonly SKColor Red = new(255, 0, 0);

    [Theory]
    [InlineData(ChartDataLabelsMode.All, ChartOrientation.Vertical, 1)]
    [InlineData(ChartDataLabelsMode.All, ChartOrientation.Horizontal, 1)]
    [InlineData(ChartDataLabelsMode.All, ChartOrientation.Vertical, -1)]
    [InlineData(ChartDataLabelsMode.All, ChartOrientation.Horizontal, -1)]
    [InlineData(ChartDataLabelsMode.Last, ChartOrientation.Vertical, 1)]
    [InlineData(ChartDataLabelsMode.MinMax, ChartOrientation.Vertical, 1)]
    public void BarsOfZeroAreLabeledNextToTheBaseline(ChartDataLabelsMode mode, ChartOrientation orientation, double sign)
    {
        // Arrange
        using var view = ZeroBars(new BarSeries(), mode, orientation, sign);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var along = layout.XAxis.ToPixel(3);
        var across = layout.YAxis.ToPixel(0);
        var direction = layout.YAxis.ToPixel(sign) > across ? 1 : -1;
        var bounds = orientation == ChartOrientation.Vertical ? new ChartRect(along - 6, across + (direction * 11) - 9, 12, 18) : new ChartRect(across + (direction * 10) - 8, along - 6, 16, 12);
        Assert.True(CountText(bitmap, bounds) > 5);
        Assert.Equal(1, view.ChartLayout.DataLabels.Count(static x => (x.Index == 3) && (x.Text == "0")));
    }

    [Fact]
    public void StackedZerosAndZerosOutsideTheAxisStayUnlabeled()
    {
        // Arrange
        using var stacked = ZeroBars(new BarSeries { StackGroup = "A" }, ChartDataLabelsMode.All, ChartOrientation.Vertical, 1);
        using var outside = ZeroBars(new BarSeries(), ChartDataLabelsMode.All, ChartOrientation.Vertical, 1);
        outside.YAxis = new NumericAxis { Minimum = 5 };

        // Act
        using var first = stacked.Paint(360, 240);
        using var second = outside.Paint(360, 240);

        // Assert
        Assert.Equal(0, CountText(first, Column(stacked)));
        Assert.Equal(0, CountText(second, Column(outside)));

        static ChartRect Column(TestClamChartView view)
        {
            var plot = view.ChartLayout.PlotBounds;
            return new ChartRect(view.ChartLayout.XAxis.ToPixel(3) - 6, plot.Y + 2, 12, plot.Height - 4);
        }
    }

    [Theory]
    [InlineData(ChartOrientation.Vertical, 20, 20)]
    [InlineData(ChartOrientation.Horizontal, 20, 20)]
    [InlineData(ChartOrientation.Vertical, 20, 20.05)]
    public void RangeBarsWithoutALengthAreDrawnAsALineWithTheirLabels(ChartOrientation orientation, double low, double high)
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Orientation = orientation;
        view.DataLabelsMode = ChartDataLabelsMode.All;
        view.YAxis = new NumericAxis { GridLinesVisible = false };
        view.Series.Add(new RangeBarSeries
        {
            ItemsSource = new List<TestSalesItem> { new() { Month = "A", Target = 10, Sales = 30 }, new() { Month = "B", Target = low, Sales = high } },
            ValueAccessors = TestSalesItem.Accessors,
            XKey = "month",
            LowKey = "target",
            HighKey = "sales",
            Color = Colors.Red
        });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var along = layout.XAxis.ToPixel(1);
        var across = layout.YAxis.ToPixel((low + high) / 2);
        var vertical = orientation == ChartOrientation.Vertical;
        var red = Enumerable.Range(-6, 13).Sum(x => (vertical ? GetPixel(bitmap, along, across + (x / 2d)) : GetPixel(bitmap, across + (x / 2d), along)) is { Red: > 200, Green: < 60 } color ? color.Alpha / 255d : 0);
        Assert.InRange(red / 2, 0.9, 1.1);
        var above = vertical ? new ChartRect(along - 10, across - 20, 20, 17) : new ChartRect(across + 3, along - 8, 20, 16);
        var below = vertical ? new ChartRect(along - 10, across + 3, 20, 17) : new ChartRect(across - 23, along - 8, 20, 16);
        Assert.True(CountText(bitmap, above) > 5);
        Assert.True(CountText(bitmap, below) > 5);
    }

    [Fact]
    public void BackgroundStaysTransparent()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new AreaSeries { ItemsSource = new List<double> { 3, 5, 4 } });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(0, bitmap.GetPixel(0, 0).Alpha);
        Assert.Equal(0, bitmap.GetPixel(bitmap.Width - 1, 0).Alpha);
    }

    [Fact]
    public void LineIsDrawnWithTheColorOfItsPosition()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 2, 2 } });
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 8, 8 } });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var first = GetPixel(bitmap, layout.XAxis.ToPixel(0.5), layout.YAxis.ToPixel(2));
        var second = GetPixel(bitmap, layout.XAxis.ToPixel(0.5), layout.YAxis.ToPixel(8));
        Assert.Equal(new SKColor(0x2A, 0x78, 0xD6), first);
        Assert.Equal(new SKColor(0xEB, 0x68, 0x34), second);
    }

    [Fact]
    public void ExplicitColorWinsOverThePalette()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 2, 2 }, Color = Colors.Lime });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(new SKColor(0, 255, 0), GetPixel(bitmap, layout.XAxis.ToPixel(0.5), layout.YAxis.ToPixel(2)));
    }

    [Fact]
    public void MarkerKnockoutIsTransparent()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new AreaSeries { ItemsSource = new List<double> { 2, 4, 6, 8 }, FillOpacity = 1 });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(3);
        var y = layout.YAxis.ToPixel(8);
        Assert.Equal(255, GetPixelAlpha(bitmap, x, y));
        Assert.Equal(0, GetPixelAlpha(bitmap, x, y + 5));
        Assert.Equal(255, GetPixelAlpha(bitmap, x - 3, y + 12));
    }

    [Fact]
    public void GridLineIsDrawnAtEachTick()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 0, 100 } });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var tick = layout.YAxis.Ticks[^1];
        var y = (int)Math.Floor(layout.YAxis.ToPixel(tick) * Scale);
        Assert.Equal(new SKColor(0xE1, 0xE0, 0xD9), bitmap.GetPixel((int)(layout.PlotBounds.X * Scale) + 2, y));
    }

    [Fact]
    public void LegendTableDrawsALineUnderTheHeaderAndEachRow()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new LineSeries { Title = "A", ItemsSource = new List<double> { 1, 2 } });
        view.Series.Add(new LineSeries { Title = "B", ItemsSource = new List<double> { 3, 4 } });
        view.LegendMode = ChartLegendMode.Table;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var legend = view.ChartLayout.Legend;
        var grid = new SKColor(0xE1, 0xE0, 0xD9);
        var x = (int)((legend.Bounds.X + 2) * Scale);
        Assert.Equal(grid, bitmap.GetPixel(x, (int)Math.Floor((legend.HeaderBounds.Bottom - 0.5) * Scale)));
        Assert.Equal(grid, bitmap.GetPixel(x, (int)Math.Floor((legend.Items[1].Bounds.Bottom - 0.5) * Scale)));
        Assert.Equal(grid, bitmap.GetPixel((int)((legend.Bounds.Right - 2) * Scale), (int)Math.Floor((legend.Items[0].Bounds.Bottom - 0.5) * Scale)));
        Assert.Equal(0, bitmap.GetPixel(x, (int)(legend.Items[0].Bounds.CenterY * Scale)).Alpha);
    }

    [Fact]
    public void LegendTableAddsNoAllocationToAFrame()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new LineSeries { Title = "A", ItemsSource = new List<double> { 1, 2 } });
        view.Series.Add(new LineSeries { Title = "B", ItemsSource = new List<double> { 3, 4 } });
        view.LegendValues = ChartLegendValues.Last | ChartLegendValues.Min | ChartLegendValues.Max | ChartLegendValues.Mean;
        using var list = view.Paint(360, 240);
        using var surface = SKSurface.Create(new SKImageInfo(720, 480));
        var idle = MeasureFrame(view, surface.Canvas);
        view.LegendMode = ChartLegendMode.Table;
        using var table = view.Paint(360, 240);

        // Act
        var allocated = MeasureFrame(view, surface.Canvas);

        // Assert
        Assert.True(view.ChartLayout.Legend.IsTable);
        Assert.Equal(idle, allocated);
    }

    [Fact]
    public void BarRoundsOnlyTheDataSide()
    {
        // Arrange
        using var up = Bars(new BarSeries { ItemsSource = Entries(10), CornerRadius = 8 });
        using var down = Bars(new BarSeries { ItemsSource = Entries(-10), CornerRadius = 8 });
        using var right = Bars(new BarSeries { ItemsSource = Entries(10), CornerRadius = 8 });
        right.Orientation = ChartOrientation.Horizontal;

        // Act
        using var upBitmap = up.Paint(360, 240);
        using var downBitmap = down.Paint(360, 240);
        using var rightBitmap = right.Paint(360, 240);

        // Assert
        var bar = GetBarBounds(up, 0, 0);
        Assert.Equal(0, GetPixelAlpha(upBitmap, bar.Left + 1, bar.Top + 1));
        Assert.Equal(0, GetPixelAlpha(upBitmap, bar.Right - 1, bar.Top + 1));
        Assert.Equal(255, GetPixelAlpha(upBitmap, bar.Left + 2, bar.Bottom - 2));
        bar = GetBarBounds(down, 0, 0);
        Assert.Equal(0, GetPixelAlpha(downBitmap, bar.Left + 1, bar.Bottom - 1));
        Assert.Equal(255, GetPixelAlpha(downBitmap, bar.Left + 2, bar.Top + 2));
        bar = GetBarBounds(right, 0, 0);
        Assert.Equal(0, GetPixelAlpha(rightBitmap, bar.Right - 1, bar.Top + 1));
        Assert.Equal(0, GetPixelAlpha(rightBitmap, bar.Right - 1, bar.Bottom - 1));
        Assert.Equal(255, GetPixelAlpha(rightBitmap, bar.Left + 2, bar.Top + 2));
    }

    [Fact]
    public void ClippedBarEndStaysSquare()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(20), CornerRadius = 8 });
        view.YAxis = new NumericAxis { Maximum = 10 };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var bar = GetBarBounds(view, 0, 0);
        var plot = view.ChartLayout.PlotBounds;
        Assert.Equal(255, GetPixelAlpha(bitmap, bar.Left + 1, plot.Y + 1));
        Assert.Equal(0, GetPixelAlpha(bitmap, bar.Left + 1, plot.Y - 1));
    }

    [Fact]
    public void StackedSegmentsLeaveATransparentGapAndOnlyTheTopIsRounded()
    {
        // Arrange
        using var view = Bars(
            new BarSeries { ItemsSource = Entries(3), StackGroup = "total", CornerRadius = 8 },
            new BarSeries { ItemsSource = Entries(7), StackGroup = "total", CornerRadius = 8 });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var axis = view.ChartLayout.YAxis;
        var lower = GetBarBounds(view, 0, 0);
        var upper = GetBarBounds(view, 1, 0);
        Assert.Equal(0, GetPixelAlpha(bitmap, lower.MidX, axis.ToPixel(3)));
        Assert.Equal(255, GetPixelAlpha(bitmap, lower.MidX, axis.ToPixel(1.5)));
        Assert.Equal(255, GetPixelAlpha(bitmap, lower.MidX, axis.ToPixel(6)));
        Assert.Equal(255, GetPixelAlpha(bitmap, lower.Left + 1, lower.Top + 2));
        Assert.Equal(0, GetPixelAlpha(bitmap, upper.Left + 1, upper.Top + 1));
    }

    [Fact]
    public void NegativeValuesUseTheNegativeColor()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(5, -5), Color = Colors.Blue, NegativeColor = Colors.Lime });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var positive = GetBarBounds(view, 0, 0);
        var negative = GetBarBounds(view, 0, 1);
        Assert.Equal(new SKColor(0, 0, 255), GetPixel(bitmap, positive.MidX, positive.MidY));
        Assert.Equal(new SKColor(0, 255, 0), GetPixel(bitmap, negative.MidX, negative.MidY));
    }

    [Fact]
    public void BarTrackFillsThePlotBehindEachBar()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(5, 10), TrackVisible = true });
        view.YAxis = new NumericAxis { GridLinesVisible = false };
        using var horizontal = Bars(new BarSeries { ItemsSource = Entries(5, 10), TrackVisible = true });
        horizontal.YAxis = new NumericAxis { GridLinesVisible = false };
        horizontal.Orientation = ChartOrientation.Horizontal;

        // Act
        using var bitmap = view.Paint(360, 240);
        using var horizontalBitmap = horizontal.Paint(360, 240);

        // Assert
        var track = new SKColor(0, 0, 0, 18);
        var bar = GetBarBounds(view, 0, 0);
        var plot = view.ChartLayout.PlotBounds;
        Assert.Equal(track, GetPixel(bitmap, bar.MidX, plot.Y + 2));
        Assert.Equal(255, GetPixelAlpha(bitmap, bar.MidX, bar.MidY));
        Assert.Equal(0, GetPixelAlpha(bitmap, bar.Left - 2, plot.Y + 2));
        bar = GetBarBounds(horizontal, 0, 0);
        plot = horizontal.ChartLayout.PlotBounds;
        Assert.Equal(track, GetPixel(horizontalBitmap, plot.Right - 2, bar.MidY));
        Assert.Equal(0, GetPixelAlpha(horizontalBitmap, plot.Right - 2, bar.Top - 2));
    }

    [Fact]
    public void BarTrackIsSharedByAStackAndTakesTheStyleColor()
    {
        // Arrange
        using var stacked = Bars(
            new BarSeries { ItemsSource = Entries(3), StackGroup = "total", TrackVisible = true },
            new BarSeries { ItemsSource = Entries(4), StackGroup = "total", TrackVisible = true });
        stacked.YAxis = new NumericAxis { Maximum = 10, GridLinesVisible = false };
        using var dark = Bars(new BarSeries { ItemsSource = Entries(3), TrackVisible = true });
        dark.YAxis = new NumericAxis { Maximum = 10, GridLinesVisible = false };
        dark.ApplyStyle(ChartStyles.Dark);
        using var custom = Bars(new BarSeries { ItemsSource = Entries(3), TrackVisible = true });
        custom.YAxis = new NumericAxis { Maximum = 10, GridLinesVisible = false };
        custom.ApplyStyle(ChartStyles.Light with { TrackColor = Colors.Lime });

        // Act
        using var stackedBitmap = stacked.Paint(360, 240);
        using var darkBitmap = dark.Paint(360, 240);
        using var customBitmap = custom.Paint(360, 240);

        // Assert
        var x = GetBarBounds(stacked, 0, 0).MidX;
        Assert.Equal(new SKColor(0, 0, 0, 18), GetPixel(stackedBitmap, x, stacked.ChartLayout.YAxis.ToPixel(9)));
        Assert.Equal(new SKColor(255, 255, 255, 18), GetPixel(darkBitmap, x, dark.ChartLayout.YAxis.ToPixel(9)));
        Assert.Equal(Lime, GetPixel(customBitmap, x, custom.ChartLayout.YAxis.ToPixel(9)));
    }

    [Fact]
    public void BarTrackAndGradientAddNoAllocationToAFrame()
    {
        // Arrange
        var bar = new BarSeries { ItemsSource = Entries(3, -2, 5), StackGroup = "total" };
        using var view = Bars(bar, new BarSeries { ItemsSource = Entries(1, 1, 1), StackGroup = "total" });
        using var solid = view.Paint(360, 240);
        using var surface = SKSurface.Create(new SKImageInfo(720, 480));
        var idle = MeasureFrame(view, surface.Canvas);
        bar.TrackVisible = true;
        view.FillMode = ChartFillMode.Gradient;
        using var styled = view.Paint(360, 240);

        // Act
        var allocated = MeasureFrame(view, surface.Canvas);

        // Assert
        Assert.Equal(idle, allocated);
    }

    [Fact]
    public void GradientBarsFadeFromTheFarthestValueToTheBaseline()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(10, 5, -10), Color = Colors.Blue, NegativeColor = Colors.Lime });
        view.FillMode = ChartFillMode.Gradient;
        view.YAxis = new NumericAxis { Minimum = -10, Maximum = 10, GridLinesVisible = false };
        using var horizontal = Bars(new BarSeries { ItemsSource = Entries(10), Color = Colors.Blue });
        horizontal.FillMode = ChartFillMode.Gradient;
        horizontal.YAxis = new NumericAxis { Maximum = 10, GridLinesVisible = false };
        horizontal.Orientation = ChartOrientation.Horizontal;

        // Act
        using var bitmap = view.Paint(360, 240);
        using var horizontalBitmap = horizontal.Paint(360, 240);

        // Assert
        var axis = view.ChartLayout.YAxis;
        var high = GetBarBounds(view, 0, 0);
        var half = GetBarBounds(view, 0, 1);
        var low = GetBarBounds(view, 0, 2);
        Assert.InRange(GetPixelAlpha(bitmap, high.MidX, axis.ToPixel(9.5)), 230, 255);
        Assert.InRange(GetPixelAlpha(bitmap, high.MidX, axis.ToPixel(0.5)), 95, 120);
        Assert.InRange(GetPixelAlpha(bitmap, half.MidX, axis.ToPixel(4.5)), 160, 185);
        var negative = GetPixel(bitmap, low.MidX, axis.ToPixel(-9.5));
        Assert.InRange(negative.Alpha, 230, 255);
        Assert.True((negative.Green > 240) && (negative.Blue < 10));
        Assert.InRange(GetPixelAlpha(bitmap, low.MidX, axis.ToPixel(-0.5)), 95, 120);
        var bar = GetBarBounds(horizontal, 0, 0);
        axis = horizontal.ChartLayout.YAxis;
        Assert.InRange(GetPixelAlpha(horizontalBitmap, axis.ToPixel(9.5), bar.MidY), 230, 255);
        Assert.InRange(GetPixelAlpha(horizontalBitmap, axis.ToPixel(0.5), bar.MidY), 95, 120);
    }

    [Fact]
    public void SeriesThresholdsKeepGradientBarsSolid()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(20, 80) });
        view.FillMode = ChartFillMode.Gradient;
        view.Series[0].Thresholds = Steps(50);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var high = GetBarBounds(view, 0, 1);
        Assert.Equal(Red, GetPixel(bitmap, high.MidX, high.Bottom - 2));
    }

    [Fact]
    public void GradientAreaStartsAtTheFillOpacity()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.FillMode = ChartFillMode.Gradient;
        view.YAxis = new NumericAxis { Maximum = 10, GridLinesVisible = false };
        view.Series.Add(new AreaSeries { ItemsSource = new List<double> { 10, 10, 10 }, Color = Colors.Blue, FillOpacity = 0.5 });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(layout.Geometries[0].X[1]);
        Assert.InRange(GetPixelAlpha(bitmap, x, layout.YAxis.ToPixel(9)), 105, 125);
        Assert.InRange(GetPixelAlpha(bitmap, x, layout.YAxis.ToPixel(1)), 5, 20);
    }

    [Fact]
    public void RangeBarSpansItsRangeAndTheAxisLeavesOutZero()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.YAxis = new NumericAxis { GridLinesVisible = false };
        view.Series.Add(RangeBars((12, 25), (8, 18)));

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var axis = layout.YAxis;
        var bar = GetBarBounds(view, 0, 0);
        Assert.True(axis.Scale.Minimum > 0);
        Assert.Equal(12, layout.Geometries[0].Start[0]);
        Assert.Equal(25, layout.Geometries[0].End[0]);
        Assert.Equal(255, GetPixelAlpha(bitmap, bar.MidX, axis.ToPixel(18)));
        Assert.Equal(0, GetPixelAlpha(bitmap, bar.MidX, axis.ToPixel(11)));
    }

    [Fact]
    public void RangeBarLabelsSitAtBothEnds()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.DataLabelsMode = ChartDataLabelsMode.All;
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 30, GridLinesVisible = false };
        view.Series.Add(RangeBars((12, 25), (8, 18)));

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var labels = view.ChartLayout.DataLabels;
        var bar = GetBarBounds(view, 0, 0);
        Assert.Equal(4, labels.Count);
        Assert.Equal(["12", "8"], labels.Where(static x => x.Low).Select(static x => x.Text).Order());
        Assert.True(CountPixels(bitmap, SKRect.Create(bar.Left - 6, bar.Top - 18, bar.Width + 12, 16), IsInk) > 3);
        Assert.True(CountPixels(bitmap, SKRect.Create(bar.Left - 6, bar.Bottom + 2, bar.Width + 12, 16), IsInk) > 3);
    }

    [Fact]
    public void RangeBarRoundsBothEndsAndShowsTheTrack()
    {
        // Arrange
        var series = RangeBars((10, 20));
        series.CornerRadius = 8;
        series.TrackVisible = true;
        using var view = new TestClamChartView();
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 30, GridLinesVisible = false };
        view.Series.Add(series);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var bar = GetBarBounds(view, 0, 0);
        var plot = view.ChartLayout.PlotBounds;
        Assert.Equal(18, GetPixelAlpha(bitmap, bar.Left + 1, bar.Top + 1));
        Assert.Equal(18, GetPixelAlpha(bitmap, bar.Left + 1, bar.Bottom - 1));
        Assert.Equal(255, GetPixelAlpha(bitmap, bar.MidX, bar.MidY));
        Assert.Equal(new SKColor(0, 0, 0, 18), GetPixel(bitmap, bar.MidX, plot.Y + 2));
    }

    [Fact]
    public void RangeBarsAddNoAllocationToAFrame()
    {
        // Arrange
        var series = RangeBars((12, 25), (8, 18));
        using var view = new TestClamChartView();
        view.Series.Add(series);
        using var plain = view.Paint(360, 240);
        using var surface = SKSurface.Create(new SKImageInfo(720, 480));
        var idle = MeasureFrame(view, surface.Canvas);
        series.TrackVisible = true;
        series.CornerRadius = 4;
        using var styled = view.Paint(360, 240);

        // Act
        var allocated = MeasureFrame(view, surface.Canvas);

        // Assert
        Assert.Equal(idle, allocated);
    }

    [Fact]
    public void BarLabelGoesInsideTheEndWhenItDoesNotFitOutside()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(5, 10), Color = Colors.Navy });
        view.DataLabelsMode = ChartDataLabelsMode.All;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var height = (float)view.ChartLayout.DataLabelHeight;
        var low = GetBarBounds(view, 0, 0);
        var high = GetBarBounds(view, 0, 1);
        Assert.True(CountPixels(bitmap, SKRect.Create(low.Left, low.Top - 4 - height, low.Width, height), IsInk) > 0);
        Assert.Equal(0, CountPixels(bitmap, SKRect.Create(low.Left, low.Top + 2, low.Width, height + 4), IsWhite));
        Assert.True(CountPixels(bitmap, SKRect.Create(high.Left, high.Top + 4, high.Width, height), IsWhite) > 0);
    }

    [Fact]
    public void StackedLabelsAreCenteredWithAContrastingColor()
    {
        // Arrange
        using var view = Bars(
            new BarSeries { ItemsSource = Entries(5), StackGroup = "total", Color = Colors.Navy },
            new BarSeries { ItemsSource = Entries(5), StackGroup = "total", Color = Colors.Yellow });
        view.DataLabelsMode = ChartDataLabelsMode.All;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var height = (float)view.ChartLayout.DataLabelHeight;
        var lower = GetBarBounds(view, 0, 0);
        var upper = GetBarBounds(view, 1, 0);
        Assert.True(CountPixels(bitmap, SKRect.Create(lower.Left, lower.MidY - (height / 2), lower.Width, height), IsWhite) > 0);
        Assert.True(CountPixels(bitmap, SKRect.Create(upper.Left, upper.MidY - (height / 2), upper.Width, height), IsDark) > 0);
    }

    [Fact]
    public void LabelsInsideADimmedBarFadeWithIt()
    {
        // Arrange
        using var view = Bars(
            new BarSeries { ItemsSource = Entries(5), StackGroup = "total", Color = Colors.Navy },
            new BarSeries { ItemsSource = Entries(5), StackGroup = "total", Color = Colors.Yellow });
        view.DataLabelsMode = ChartDataLabelsMode.All;
        view.SelectionMode = ChartSelectionMode.Item;
        view.SelectedItems = [view.Series[0].At(0)];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var height = (float)view.ChartLayout.DataLabelHeight;
        var lower = GetBarBounds(view, 0, 0);
        var upper = GetBarBounds(view, 1, 0);
        Assert.True(CountPixels(bitmap, SKRect.Create(lower.Left, lower.MidY - (height / 2), lower.Width, height), IsWhite) > 0);
        Assert.Equal(0, CountPixels(bitmap, SKRect.Create(upper.Left, upper.MidY - (height / 2), upper.Width, height), static color => (color.Alpha > 200) && IsDark(color)));
    }

    [Fact]
    public void LineLabelsMoveBelowWhenTheyWouldOverlap()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.DataLabelsMode = ChartDataLabelsMode.Last;
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 10 };
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 5, 5 } });
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 5, 5 } });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var plot = layout.PlotBounds;
        var y = (float)layout.YAxis.ToPixel(5);
        var height = (float)layout.DataLabelHeight;
        var offset = 4 + 2 + 4;
        Assert.True(CountPixels(bitmap, SKRect.Create((float)plot.Right - 40, y - offset - height, 40, height), IsInk) > 0);
        Assert.True(CountPixels(bitmap, SKRect.Create((float)plot.Right - 40, y + offset, 40, height), IsInk) > 0);
    }

    [Theory]
    [InlineData(2, false, false)]
    [InlineData(200, false, true)]
    [InlineData(200, true, false)]
    public void LineLabelsKeepClearOnlyOfWhatIsDrawnAtThePoint(int count, bool live, bool close)
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Density = ChartDensity.Full;
        view.DataLabelsMode = ChartDataLabelsMode.Last;
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 10, GridLinesVisible = false };
        view.Series.Add(new LineSeries { ItemsSource = Enumerable.Repeat(5d, count).ToList(), LiveIndicatorVisible = live });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var plot = layout.PlotBounds;
        var y = (float)layout.YAxis.ToPixel(5);
        Assert.Equal(close, CountPixels(bitmap, SKRect.Create((float)plot.Right - 40, y - 10, 40, 3), IsInk) > 0);
    }

    [Fact]
    public void SelectionDimsTheOtherBars()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(10, 20, 30) });
        view.SelectionMode = ChartSelectionMode.Item;
        view.Select(1);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var other = GetBarBounds(view, 0, 0);
        var selected = GetBarBounds(view, 0, 1);
        Assert.Equal(255, GetPixelAlpha(bitmap, selected.MidX, selected.MidY));
        Assert.Equal((byte)Math.Round(255 * ChartStyles.Light.DimmedOpacity), GetPixelAlpha(bitmap, other.MidX, other.MidY));
    }

    [Fact]
    public void SelectedPointOfALineGetsAMarker()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new LineSeries { ItemsSource = Entries(10, 20, 30, 40) });
        view.Series.Add(new LineSeries { ItemsSource = Entries(40, 30, 20, 10), Color = Colors.Lime });
        view.SelectionMode = ChartSelectionMode.Item;
        view.Select(1);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var marker = GetPixel(bitmap, layout.XAxis.ToPixel(1), layout.YAxis.ToPixel(20) - 3);
        var dimmed = GetPixel(bitmap, layout.XAxis.ToPixel(0.5), layout.YAxis.ToPixel(35));
        Assert.Equal(new SKColor(0x2A, 0x78, 0xD6), marker);
        Assert.Equal((byte)Math.Round(255 * ChartStyles.Light.DimmedOpacity), dimmed.Alpha);
    }

    [Fact]
    public void TrackballDrawsTheLineAndTheTooltip()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.TrackballMode = ChartTrackballMode.Touch;
        view.Series.Add(new LineSeries { Title = "Sales", ItemsSource = Entries(10, 20, 30, 40) });
        using var first = view.Paint(360, 240);
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(2);

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, new Point(x, 150), 0);
        using var bitmap = view.Paint(360, 240);

        // Assert
        var style = ChartStyles.Light;
        var tooltip = GetPixel(bitmap, x + 10, 150 - 48 - 3);
        Assert.Equal(style.TrackballLineColor.ToSKColor(), bitmap.GetPixel((int)Math.Floor(x * Scale), (int)((layout.PlotBounds.Y + 5) * Scale)));
        Assert.Equal(style.TooltipBackground.ToSKColor().Alpha, tooltip.Alpha);
        Assert.True(tooltip.Red >= 250);
        Assert.Equal(0, GetPixelAlpha(first, x + 10, 150 - 48 - 3));
    }

    [Fact]
    public void PressedOverlayCoversAMinimalChart()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(10, 20, 30) });
        view.ChartTapped += static (_, _) => { };
        using var idle = view.Paint(150, 90);

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, new Point(5, 5), 0);
        using var pressed = view.Paint(150, 90);

        // Assert
        Assert.Equal(0, GetPixelAlpha(idle, 2, 2));
        Assert.Equal(ChartStyles.Light.PressedOverlayColor.ToSKColor().Alpha, GetPixelAlpha(pressed, 2, 2));
    }

    [Fact]
    public void EmptyChartDrawsNothingWithoutText()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new LineSeries { ItemsSource = new List<double>() });
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { Double.NaN, Double.NaN }, IsVisible = false });

        // Act
        using var bitmap = view.Paint(200, 120);

        // Assert
        Assert.Equal(0, CountVisiblePixels(bitmap));
    }

    [Fact]
    public void HiddenDataKeepsTheLegendAndTheAxesUnderTheEmptyText()
    {
        // Arrange
        using var view = new TestClamChartView();
        using var plain = new TestClamChartView();
        view.LegendVisible = true;
        view.EmptyText = "No data";
        plain.LegendVisible = true;
        view.Series.Add(new LineSeries { Title = "A", ItemsSource = new List<double>() });
        view.Series.Add(new LineSeries { Title = "B", ItemsSource = new List<double> { 1, 2 }, IsVisible = false });
        plain.Series.Add(new LineSeries { Title = "A", ItemsSource = new List<double>() });
        plain.Series.Add(new LineSeries { Title = "B", ItemsSource = new List<double> { 1, 2 }, IsVisible = false });

        // Act
        using var bitmap = view.Paint(300, 200);
        using var withoutText = plain.Paint(300, 200);

        // Assert
        var marker = view.ChartLayout.Legend.Items[1].Marker;
        Assert.True(GetPixelAlpha(bitmap, marker.CenterX, marker.CenterY) > 0);
        Assert.True(CountVisiblePixels(bitmap) > CountVisiblePixels(withoutText));
    }

    [Fact]
    public void SeriesOfOnlyMissingValuesShowOnlyTheEmptyText()
    {
        // Arrange
        using var view = new TestClamChartView();
        using var empty = new TestClamChartView();
        view.EmptyText = "No data";
        empty.EmptyText = "No data";
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { Double.NaN, Double.NaN } });

        // Act
        using var bitmap = view.Paint(200, 120);
        using var expected = empty.Paint(200, 120);

        // Assert
        Assert.Equal(CountVisiblePixels(expected), CountVisiblePixels(bitmap));
    }

    [Fact]
    public void EmptyTextIsDrawn()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.EmptyText = "No data";

        // Act
        using var bitmap = view.Paint(200, 120);

        // Assert
        Assert.True(CountVisiblePixels(bitmap) > 0);
    }

    [Fact]
    public void ThresholdLinesAreDashedAndTranslucent()
    {
        // Arrange
        using var view = ThresholdChart(null);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.PlotBounds.X;
        var y = layout.YAxis.ToPixel(33);
        Assert.Equal(Red.WithAlpha(178), GetPixel(bitmap, x + 5, y));
        Assert.Equal(Red.WithAlpha(178), GetPixel(bitmap, x + 5, y - 0.5));
        Assert.Equal(Red.WithAlpha(178), GetPixel(bitmap, x + 5, y + 0.5));
        Assert.Equal(0, GetPixelAlpha(bitmap, x + 15, y));
        Assert.Equal(0, GetPixelAlpha(bitmap, x + 5, y + 1.5));
    }

    [Fact]
    public void ThresholdLabelIsDrawnAboveTheRightEndOfItsLine()
    {
        // Arrange
        using var labeled = ThresholdChart("Limit");
        using var plain = ThresholdChart(null);

        // Act
        using var labeledBitmap = labeled.Paint(360, 240);
        using var plainBitmap = plain.Paint(360, 240);

        // Assert
        var layout = labeled.ChartLayout;
        var y = (float)layout.YAxis.ToPixel(33);
        var area = SKRect.Create((float)layout.PlotBounds.Right - 60, y - 16, 60, 14);
        Assert.True(CountPixels(labeledBitmap, area, IsRed) > 10);
        Assert.Equal(0, CountPixels(plainBitmap, area, IsRed));
    }

    [Fact]
    public void ThresholdLinesOfTheSecondaryAxisFollowItsScale()
    {
        // Arrange
        using var labeled = DualAxisChart(ChartThresholdsMode.Lines, [new ChartThreshold { Value = 33, Color = Colors.Lime }, new ChartThreshold { Value = 6.6, Color = Colors.Red, Label = "Limit", YAxis = ChartAxisTarget.Secondary }]);
        using var plain = DualAxisChart(ChartThresholdsMode.Lines, [new ChartThreshold { Value = 33, Color = Colors.Lime }, new ChartThreshold { Value = 6.6, Color = Colors.Red, YAxis = ChartAxisTarget.Secondary }]);

        // Act
        using var labeledBitmap = labeled.Paint(360, 240);
        using var plainBitmap = plain.Paint(360, 240);

        // Assert
        var layout = labeled.ChartLayout;
        var x = layout.PlotBounds.X + 5;
        var y = (float)layout.SecondaryYAxis.ToPixel(6.6);
        Assert.Equal(Lime.WithAlpha(178), GetPixel(labeledBitmap, x, layout.YAxis.ToPixel(33)));
        Assert.Equal(Red.WithAlpha(178), GetPixel(labeledBitmap, x, y));
        var area = SKRect.Create((float)layout.PlotBounds.Right - 60, y - 16, 60, 14);
        Assert.True(CountPixels(labeledBitmap, area, IsRed) > 10);
        Assert.Equal(0, CountPixels(plainBitmap, area, IsRed));
    }

    [Fact]
    public void ThresholdBandsOfTheSecondaryAxisFollowItsScale()
    {
        // Arrange
        using var view = DualAxisChart(ChartThresholdsMode.Bands, [new ChartThreshold { Color = Colors.Lime, YAxis = ChartAxisTarget.Secondary }, new ChartThreshold { Value = 5, Color = Colors.Red, YAxis = ChartAxisTarget.Secondary }]);
        view.YAxis = new NumericAxis { GridLinesVisible = false };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.PlotBounds.X + 2;
        Assert.Equal(Lime.WithAlpha(38), GetPixel(bitmap, x, layout.SecondaryYAxis.ToPixel(2.5)));
        Assert.Equal(Red.WithAlpha(38), GetPixel(bitmap, x, layout.SecondaryYAxis.ToPixel(7.5)));
    }

    [Fact]
    public void SeriesThresholdsPaintOnlyTheirSeriesAndIgnoreTheAxisOfTheThreshold()
    {
        // Arrange
        using var view = DualAxisChart(ChartThresholdsMode.None, []);
        view.Series[1].Thresholds = [new ChartThreshold { Color = Colors.Lime }, new ChartThreshold { Value = 5, Color = Colors.Red, YAxis = ChartAxisTarget.Primary }];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(Red, GetPixel(bitmap, layout.XAxis.ToPixel(0.25), layout.SecondaryYAxis.ToPixel(7.5)));
        Assert.Equal(Lime, GetPixel(bitmap, layout.XAxis.ToPixel(0.75), layout.SecondaryYAxis.ToPixel(2.5)));
        Assert.Equal(new SKColor(0, 0, 255), GetPixel(bitmap, layout.XAxis.ToPixel(0.75), layout.YAxis.ToPixel(75)));
    }

    [Fact]
    public void ThresholdBandsTintEachRegionBehindTheSeries()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(80), Color = Colors.Blue });
        view.YAxis = new NumericAxis { GridLinesVisible = false };
        view.Thresholds = Steps(50);
        view.ThresholdsMode = ChartThresholdsMode.Bands;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.PlotBounds.X + 2;
        var bar = GetBarBounds(view, 0, 0);
        Assert.Equal(Lime.WithAlpha(38), GetPixel(bitmap, x, layout.YAxis.ToPixel(25)));
        Assert.Equal(Red.WithAlpha(38), GetPixel(bitmap, x, layout.YAxis.ToPixel(75)));
        Assert.Equal(new SKColor(0, 0, 255), GetPixel(bitmap, bar.MidX, layout.YAxis.ToPixel(75)));
    }

    [Fact]
    public void SeriesThresholdsPaintTheLineByRegionAndStayOutOfTheRange()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 0, 100 } });
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 100, 0 }, YAxis = ChartAxisTarget.Secondary, Color = Colors.Blue });
        view.Series[0].Thresholds = [.. Steps(50), new ChartThreshold { Value = 500, Color = Colors.Yellow }];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(Lime, GetPixel(bitmap, layout.XAxis.ToPixel(0.25), layout.YAxis.ToPixel(25)));
        Assert.Equal(Red, GetPixel(bitmap, layout.XAxis.ToPixel(0.75), layout.YAxis.ToPixel(75)));
        Assert.Equal(new SKColor(0, 0, 255), GetPixel(bitmap, layout.XAxis.ToPixel(0.25), layout.SecondaryYAxis.ToPixel(75)));
        Assert.Equal(100, layout.YAxis.Scale.Maximum);
    }

    [Fact]
    public void SeriesThresholdsPaintBarsByTheirValueAndAreasByRegion()
    {
        // Arrange
        using var bars = Bars(new BarSeries { ItemsSource = Entries(20, 80) });
        bars.Series[0].Thresholds = Steps(50);
        using var area = new TestClamChartView();
        area.Series.Add(new AreaSeries { ItemsSource = new List<double> { 0, 100 }, FillOpacity = 1 });
        area.Series[0].Thresholds = Steps(50);

        // Act
        using var barBitmap = bars.Paint(360, 240);
        using var areaBitmap = area.Paint(360, 240);

        // Assert
        var low = GetBarBounds(bars, 0, 0);
        var high = GetBarBounds(bars, 0, 1);
        Assert.Equal(Lime, GetPixel(barBitmap, low.MidX, low.MidY));
        Assert.Equal(Red, GetPixel(barBitmap, high.MidX, high.MidY));
        Assert.Equal(Red, GetPixel(barBitmap, high.MidX, high.Bottom - 2));
        var layout = area.ChartLayout;
        var x = layout.XAxis.ToPixel(0.75);
        Assert.Equal(Lime, GetPixel(areaBitmap, x, layout.YAxis.ToPixel(30)));
        Assert.Equal(Red, GetPixel(areaBitmap, x, layout.YAxis.ToPixel(60)));
    }

    [Fact]
    public void SeriesThresholdsPaintStackedMarkersByTheirStackedPosition()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Density = ChartDensity.Full;
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 100, GridLinesVisible = false };
        view.Series.Add(new AreaSeries { ItemsSource = new List<double> { 30, 30, 30 }, StackGroup = "S", ShowMarkers = ChartVisibilityMode.Always });
        view.Series.Add(new AreaSeries { ItemsSource = new List<double> { 30, 30, 30 }, StackGroup = "S", ShowMarkers = ChartVisibilityMode.Always });
        view.Series[0].Thresholds = Steps(50);
        view.Series[1].Thresholds = view.Series[0].Thresholds;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(layout.Geometries[1].X[1]);
        Assert.Equal(Lime, GetPixel(bitmap, x, layout.YAxis.ToPixel(30) - 2));
        Assert.Equal(Red, GetPixel(bitmap, x, layout.YAxis.ToPixel(60) - 2));
    }

    [Fact]
    public void SeriesThresholdsPaintTrackedMarkersOfStacksByTheirStackedPosition()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Density = ChartDensity.Full;
        view.TrackballMode = ChartTrackballMode.Touch;
        view.TooltipVisible = false;
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 100, GridLinesVisible = false };
        view.Series.Add(new AreaSeries { ItemsSource = new List<double> { 30, 30, 30 }, StackGroup = "S", ShowMarkers = ChartVisibilityMode.Never });
        view.Series.Add(new AreaSeries { ItemsSource = new List<double> { 30, 30, 30 }, StackGroup = "S", ShowMarkers = ChartVisibilityMode.Never });
        view.Series[0].Thresholds = Steps(50);
        view.Series[1].Thresholds = view.Series[0].Thresholds;
        using var first = view.Paint(360, 240);
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(layout.Geometries[1].X[1]);

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, new Point(x, 150), 0);
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Lime, GetPixel(bitmap, x, layout.YAxis.ToPixel(30)));
        Assert.Equal(Red, GetPixel(bitmap, x, layout.YAxis.ToPixel(60)));
    }

    [Fact]
    public void ReferenceLineIsDashedAndDrawnOverTheSeries()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(80), Color = Colors.Blue });
        view.YAxis = new NumericAxis { GridLinesVisible = false };
        view.Annotations.Add(new ChartReferenceLine { Value = 33 });
        view.Annotations.Add(new ChartReferenceLine { Value = 66, DashPattern = [] });
        view.Annotations.Add(new ChartReferenceLine { Value = 15, DashPattern = [2, 6], Color = Colors.Red });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var color = ChartStyles.Light.SecondaryTextColor.ToSKColor();
        var x = layout.PlotBounds.X;
        var dashed = layout.YAxis.ToPixel(33);
        var solid = layout.YAxis.ToPixel(66);
        var custom = layout.YAxis.ToPixel(15);
        var bar = GetBarBounds(view, 0, 0);
        Assert.Equal(color, GetPixel(bitmap, x + 2, dashed));
        Assert.Equal(0, GetPixelAlpha(bitmap, x + 6, dashed));
        Assert.Equal(color, GetPixel(bitmap, x + 6, solid));
        Assert.Equal(color, GetPixel(bitmap, bar.MidX, solid));
        Assert.Equal(new SKColor(0, 0, 255), GetPixel(bitmap, bar.MidX, solid + 2));
        Assert.Equal(Red, GetPixel(bitmap, x + 1, custom));
        Assert.Equal(0, GetPixelAlpha(bitmap, x + 4, custom));
        Assert.Equal(Red, GetPixel(bitmap, x + 9, custom));
    }

    [Fact]
    public void ReferenceBandTintsItsRangeUnderTheSeriesWithItsLabel()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(80), Color = Colors.Blue });
        view.YAxis = new NumericAxis { GridLinesVisible = false };
        view.Annotations.Add(new ChartReferenceBand { Start = 40, End = 20, Color = Colors.Lime, Label = "Normal" });
        view.Annotations.Add(new ChartReferenceBand { Start = 60, End = 70 });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.PlotBounds.X + 100;
        var bar = GetBarBounds(view, 0, 0);
        var muted = GetPixel(bitmap, x, layout.YAxis.ToPixel(65));
        var label = SKRect.Create((float)layout.PlotBounds.X, (float)layout.YAxis.ToPixel(40), 60, 16);
        Assert.Equal(Lime.WithAlpha(38), GetPixel(bitmap, x, layout.YAxis.ToPixel(25)));
        Assert.Equal(new SKColor(0, 0, 255), GetPixel(bitmap, bar.MidX, layout.YAxis.ToPixel(30)));
        Assert.Equal(0, GetPixelAlpha(bitmap, x, layout.YAxis.ToPixel(50)));
        Assert.Equal(38, muted.Alpha);
        Assert.InRange(muted.Red, 0x85, 0x8D);
        Assert.True(CountPixels(bitmap, label, static color => (color.Alpha > 128) && (color.Green > 200) && (color.Red < 100)) > 10);
    }

    [Fact]
    public void ReferenceLineOnATimeAxisIsDrawnAtItsTime()
    {
        // Arrange
        var start = new DateTime(2026, 10, 1, 9, 0, 0);
        using var view = new TestClamChartView();
        view.TimeZone = TimeZoneInfo.Utc;
        view.Series.Add(new LineSeries { ItemsSource = new List<ChartTimePoint> { new(start, 10), new(start.AddHours(4), 10.5) } });
        view.Annotations.Add(new ChartReferenceLine { Axis = ChartAnnotationAxis.X, Time = start.AddHours(1), DashPattern = [] });
        view.Annotations.Add(new ChartReferenceLine { Axis = ChartAnnotationAxis.X, Value = 3 });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(start.AddHours(1).Ticks);
        Assert.Equal(ChartStyles.Light.SecondaryTextColor.ToSKColor(), GetPixel(bitmap, x, layout.PlotBounds.Y + 3));
        Assert.Single(layout.Annotations);
    }

    [Fact]
    public void ScatterPointIsAHalfFilledShapeWithAnOutline()
    {
        // Arrange
        using var circle = Scatter(ChartMarkerShape.Circle);
        using var square = Scatter(ChartMarkerShape.Square);

        // Act
        using var circleBitmap = circle.Paint(360, 240);
        using var squareBitmap = square.Paint(360, 240);

        // Assert
        var layout = circle.ChartLayout;
        var x = layout.XAxis.ToPixel(5);
        var y = layout.YAxis.ToPixel(4.3);
        var blue = new SKColor(0, 0, 255);
        Assert.Equal(blue.WithAlpha(128), GetPixel(circleBitmap, x, y));
        Assert.Equal(blue, GetPixel(circleBitmap, x + 10, y));
        Assert.Equal(0, GetPixelAlpha(circleBitmap, x + 8, y + 8));
        Assert.Equal(blue.WithAlpha(128), GetPixel(squareBitmap, x + 8, y + 8));
        Assert.Equal(blue, GetPixel(squareBitmap, x + 10, y + 5));
    }

    [Fact]
    public void ScatterDiamondIsTheSquareTurnedBy45Degrees()
    {
        // Arrange
        using var view = Scatter(ChartMarkerShape.Diamond);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(5);
        var y = layout.YAxis.ToPixel(4.3);
        Assert.Equal(new SKColor(0, 0, 255, 128), GetPixel(bitmap, x, y - 12));
        Assert.Equal(0, GetPixelAlpha(bitmap, x + 8, y + 8));
    }

    [Theory]
    [InlineData(ChartMarkerShape.Circle, false, false)]
    [InlineData(ChartMarkerShape.Square, true, false)]
    [InlineData(ChartMarkerShape.Diamond, false, true)]
    public void LineMarkersTakeTheShape(ChartMarkerShape shape, bool corner, bool tip)
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Density = ChartDensity.Full;
        view.YAxis = new NumericAxis { GridLinesVisible = false };
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 5, 5, 5 }, Color = Colors.Lime, ShowMarkers = ChartVisibilityMode.Always, MarkerShape = shape });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(layout.Geometries[0].X[1]);
        var y = layout.YAxis.ToPixel(5);
        Assert.Equal(255, GetPixelAlpha(bitmap, x, y - 2));
        Assert.Equal(corner, GetPixelAlpha(bitmap, x + 3.4, y - 3.4) > 200);
        Assert.Equal(tip, GetPixelAlpha(bitmap, x, y - 4.6) > 200);
    }

    [Theory]
    [InlineData(ChartMarkerShape.Circle, 255)]
    [InlineData(ChartMarkerShape.Square, 0)]
    public void MarkerKnockoutFollowsTheShape(ChartMarkerShape shape, int alpha)
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Density = ChartDensity.Full;
        view.Series.Add(new AreaSeries { ItemsSource = new List<double> { 5, 5, 5 }, FillOpacity = 1, ShowMarkers = ChartVisibilityMode.Always, MarkerShape = shape });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(layout.Geometries[0].X[1]);
        var y = layout.YAxis.ToPixel(5);
        Assert.Equal(alpha, GetPixelAlpha(bitmap, x + 5, y + 5));
    }

    [Fact]
    public void BubblesTakeTheirSizeAndFitInTheAutomaticRange()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.XAxis = new NumericAxis { GridLinesVisible = false };
        view.YAxis = new NumericAxis { GridLinesVisible = false };
        view.Series.Add(new BubbleSeries { ItemsSource = BubblePoints(), SizeSelector = static x => ((ChartPoint)x).X * 10, Color = Colors.Blue });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var sizes = layout.Geometries[0].Size;
        var plot = layout.PlotBounds;
        var largeX = layout.XAxis.ToPixel(10);
        var largeY = layout.YAxis.ToPixel(20);
        var smallX = layout.XAxis.ToPixel(1);
        var smallY = layout.YAxis.ToPixel(11);
        Assert.Equal(Math.Sqrt(217.6), sizes[0], 9);
        Assert.Equal(Math.Sqrt(832), sizes[1], 9);
        Assert.Equal(40, sizes[2], 9);
        Assert.True(largeX + 20 <= plot.Right + 1e-6);
        Assert.True(largeY - 20 >= plot.Y - 1e-6);
        Assert.True(GetPixelAlpha(bitmap, largeX + 17, largeY) > 0);
        Assert.Equal(0, GetPixelAlpha(bitmap, smallX + 10, smallY));
    }

    [Fact]
    public void BubblesCanTakeTheirSizeFromTheSmallestValue()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new BubbleSeries { ItemsSource = BubblePoints(), SizeSelector = static x => ((ChartPoint)x).X * 10, SizeIncludesZero = false });
        view.Series.Add(new BubbleSeries { ItemsSource = new List<ChartPoint> { new(3, 13) }, SizeSelector = static _ => 55 });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var sizes = layout.Geometries[0].Size;
        Assert.Equal(8, sizes[0], 9);
        Assert.Equal(Math.Sqrt(64 + (1536 * 40d / 90)), sizes[1], 9);
        Assert.Equal(40, sizes[2], 9);
        Assert.Equal(Math.Sqrt(64 + (1536 * 0.55)), layout.Geometries[1].Size[0], 9);
    }

    [Fact]
    public void BubblesOfEqualSizeTakeTheSmallestSizeFromTheSmallestValue()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new BubbleSeries { ItemsSource = BubblePoints(), SizeSelector = static _ => 30, SizeIncludesZero = false });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal([8d, 8d, 8d], view.ChartLayout.Geometries[0].Size.ToArray());
    }

    [Fact]
    public void BubblesAddNoAllocationToAFrame()
    {
        // Arrange
        using var scatter = new TestClamChartView();
        scatter.XAxis = new NumericAxis { Minimum = 0, Maximum = 12 };
        scatter.YAxis = new NumericAxis { Minimum = 0, Maximum = 24 };
        scatter.Series.Add(new ScatterSeries { ItemsSource = BubblePoints() });
        using var bubbles = new TestClamChartView();
        bubbles.XAxis = new NumericAxis { Minimum = 0, Maximum = 12 };
        bubbles.YAxis = new NumericAxis { Minimum = 0, Maximum = 24 };
        bubbles.Series.Add(new BubbleSeries { ItemsSource = BubblePoints(), SizeSelector = static x => ((ChartPoint)x).X });
        using var first = scatter.Paint(360, 240);
        using var second = bubbles.Paint(360, 240);
        using var surface = SKSurface.Create(new SKImageInfo(720, 480));
        var idle = MeasureFrame(scatter, surface.Canvas);

        // Act
        var allocated = MeasureFrame(bubbles, surface.Canvas);

        // Assert
        Assert.Equal(idle, allocated);
    }

    [Fact]
    public void SeriesThresholdsPaintEachScatterPointByItsValue()
    {
        // Arrange
        using var view = Scatter(ChartMarkerShape.Circle);
        view.Series[0].Thresholds = Steps(5);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(Lime.WithAlpha(128), GetPixel(bitmap, layout.XAxis.ToPixel(5), layout.YAxis.ToPixel(4.3)));
        Assert.Equal(Red.WithAlpha(128), GetPixel(bitmap, layout.XAxis.ToPixel(10) - 4, layout.YAxis.ToPixel(10) + 4));
    }

    [Fact]
    public void VerticalAxisTitleIsDrawnTurned()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.YAxis = new NumericAxis { Title = "Sales", TitleOrientation = ChartOrientation.Vertical };
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 1, 2, 3 } });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var area = view.ChartLayout.YAxis.TitleArea;
        var middle = (float)area.CenterY;
        Assert.True(CountPixels(bitmap, new SKRect((float)area.X, middle - 12, (float)area.Right, middle - 6), static x => x.Alpha > 0) > 0);
        Assert.True(CountPixels(bitmap, new SKRect((float)area.X, middle + 6, (float)area.Right, middle + 12), static x => x.Alpha > 0) > 0);
        Assert.Equal(0, CountPixels(bitmap, new SKRect((float)area.X, (float)area.Y, (float)area.Right, middle - 24), static x => x.Alpha > 0));
    }

    [Fact]
    public void SortedLegendHeaderUsesThePrimaryTextColor()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.LegendMode = ChartLegendMode.Table;
        view.LegendValues = ChartLegendValues.Max;
        view.LegendSortBy = ChartLegendSortKey.Max;
        view.LegendSortMode = ChartSortMode.Descending;
        view.Series.Add(new LineSeries { Title = "a", ItemsSource = new List<double> { 1, 4 } });
        view.Series.Add(new LineSeries { Title = "b", ItemsSource = new List<double> { 2, 9 } });

        // Act
        using var bitmap = view.Paint(360, 400);

        // Assert
        var cells = view.ChartLayout.Legend.Cells;
        var sorted = cells.First(static cell => cell.Sorted);
        var plain = cells.First(static cell => (cell.Row < 0) && !cell.Sorted);
        Assert.True(CountPixels(bitmap, ToSkRect(sorted.Bounds), IsPrimaryInk) > 0, "並べ替え中の見出しが濃い文字色で描かれていない");
        Assert.Equal(0, CountPixels(bitmap, ToSkRect(plain.Bounds), IsPrimaryInk));
    }

    [Fact]
    public void SortedLegendHeaderShowsTheDirection()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.LegendMode = ChartLegendMode.Table;
        view.LegendValues = ChartLegendValues.Max;
        view.LegendSortBy = ChartLegendSortKey.Max;
        view.LegendSortMode = ChartSortMode.Descending;
        view.Series.Add(new LineSeries { Title = "a", ItemsSource = new List<double> { 1, 4 } });
        view.Series.Add(new LineSeries { Title = "b", ItemsSource = new List<double> { 2, 9 } });

        // Act
        using var descending = view.Paint(360, 400);
        var arrow = view.ChartLayout.Legend.SortArrow;
        view.LegendSortMode = ChartSortMode.Ascending;
        using var ascending = view.Paint(360, 400);

        // Assert
        var center = (float)arrow.CenterX;
        var top = new SKRect(center - 0.5f, (float)arrow.Y - 0.25f, center + 0.5f, (float)arrow.Y + 0.25f);
        var bottom = new SKRect(center - 0.5f, (float)arrow.Bottom - 0.25f, center + 0.5f, (float)arrow.Bottom + 0.25f);
        Assert.True(CountPixels(descending, bottom, static x => x.Alpha > 0) > 0);
        Assert.Equal(0, CountPixels(descending, top, static x => x.Alpha > 0));
        Assert.True(CountPixels(ascending, top, static x => x.Alpha > 0) > 0);
        Assert.Equal(0, CountPixels(ascending, bottom, static x => x.Alpha > 0));
    }

    [Fact]
    public void EverySelectedBarKeepsItsColor()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(10, 20, 30) }, new BarSeries { ItemsSource = Entries(10, 20, 30) });
        view.MultiSelectEnabled = true;
        view.SelectionMode = ChartSelectionMode.Item;
        view.SelectedItems = [view.Series[0].At(0), view.Series[1].At(2)];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var dimmed = (byte)Math.Round(255 * ChartStyles.Light.DimmedOpacity);
        Assert.Equal([255, dimmed, dimmed], GetBarAlphas(view, bitmap, 0));
        Assert.Equal([dimmed, dimmed, 255], GetBarAlphas(view, bitmap, 1));
    }

    [Fact]
    public void EverySelectedColumnKeepsItsColor()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(10, 20, 30) }, new BarSeries { ItemsSource = Entries(10, 20, 30) });
        view.MultiSelectEnabled = true;
        view.SelectionMode = ChartSelectionMode.Category;
        view.SelectedItems = [view.Series[0].At(0), view.Series[1].At(2)];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var dimmed = (byte)Math.Round(255 * ChartStyles.Light.DimmedOpacity);
        Assert.Equal([255, dimmed, 255], GetBarAlphas(view, bitmap, 0));
        Assert.Equal([255, dimmed, 255], GetBarAlphas(view, bitmap, 1));
    }

    private static byte[] GetBarAlphas(TestClamChartView view, SKBitmap bitmap, int seriesIndex) =>
        Enumerable.Range(0, 3).Select(x => GetBarBounds(view, seriesIndex, x)).Select(x => GetPixelAlpha(bitmap, x.MidX, x.MidY + 4)).ToArray();

    [Fact]
    public void SeriesWithoutTheSelectedXGetsNoMarker()
    {
        // Arrange
        var first = new LineSeries { ItemsSource = new List<ChartPoint> { new(0, 12), new(1, 12), new(2, 12) }, ShowMarkers = ChartVisibilityMode.Never };
        var second = new LineSeries { ItemsSource = new List<ChartPoint> { new(0, 26), new(2, 26) }, ShowMarkers = ChartVisibilityMode.Never };
        using var view = new TestClamChartView();
        view.SelectionMode = ChartSelectionMode.Category;
        view.MultiSelectEnabled = true;
        view.LegendVisible = false;
        view.Series.Add(first);
        view.Series.Add(second);
        using var idle = view.Paint(360, 240);

        // Act
        view.SelectedItems = [first.At(1), new ChartSelection(null, new ChartPoint(9, 9))];
        using var one = view.Paint(360, 240);
        view.SelectedItems = [first.At(1), first.At(2)];
        using var two = view.Paint(360, 240);

        // Assert
        Assert.Equal([false, true, false], Enumerable.Range(0, 3).Select(x => IsChanged(one, x, 12)));
        Assert.Equal([false, false, false], Enumerable.Range(0, 3).Select(x => IsChanged(one, x, 26)));
        Assert.Equal([false, true, true], Enumerable.Range(0, 3).Select(x => IsChanged(two, x, 12)));
        Assert.Equal([false, false, true], Enumerable.Range(0, 3).Select(x => IsChanged(two, x, 26)));

        bool IsChanged(SKBitmap bitmap, double x, double y)
        {
            var layout = view.ChartLayout;
            var left = layout.XAxis.ToPixel(x);
            var top = layout.YAxis.ToPixel(y) + 3;
            return GetPixel(bitmap, left, top) != GetPixel(idle, left, top);
        }
    }

    [Fact]
    public void LinesWithoutASelectedPointAreDimmed()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.SelectionMode = ChartSelectionMode.Item;
        view.MultiSelectEnabled = true;
        view.LegendVisible = false;
        for (var i = 1; i <= 3; i++)
        {
            view.Series.Add(new LineSeries { ItemsSource = Entries((i * 7) + 5, (i * 7) + 5, (i * 7) + 5), ShowMarkers = ChartVisibilityMode.Never, Thickness = 6 });
        }

        view.SelectedItems = [view.Series[0].At(0), view.Series[2].At(0)];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(1.5);
        Assert.Equal(255, GetPixelAlpha(bitmap, x, layout.YAxis.ToPixel(12)));
        Assert.InRange(GetPixelAlpha(bitmap, x, layout.YAxis.ToPixel(19)), 1, 200);
        Assert.Equal(255, GetPixelAlpha(bitmap, x, layout.YAxis.ToPixel(26)));
    }

    [Fact]
    public void OneSelectionInHiddenSeriesDoesNotDimTheOthers()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(10, 20, 30) }, new BarSeries { ItemsSource = Entries(10, 20, 30), IsVisible = false });
        view.SelectionMode = ChartSelectionMode.Item;
        view.SelectedItems = [view.Series[1].At(2)];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var bar = GetBarBounds(view, 0, 0);
        Assert.Equal(255, GetPixelAlpha(bitmap, bar.MidX, bar.MidY));
    }

    [Fact]
    public void SelectionInHiddenSeriesDoesNotDimTheOthers()
    {
        // Arrange
        using var view = Bars(new BarSeries { ItemsSource = Entries(10, 20, 30) }, new BarSeries { ItemsSource = Entries(10, 20, 30), IsVisible = false });
        view.MultiSelectEnabled = true;
        view.SelectionMode = ChartSelectionMode.Item;
        view.SelectedItems = [view.Series[1].At(0), view.Series[1].At(2)];

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var bar = GetBarBounds(view, 0, 0);
        Assert.Equal(255, GetPixelAlpha(bitmap, bar.MidX, bar.MidY));
    }

    [Theory]
    [InlineData(ChartSelectionMode.Item, false)]
    [InlineData(ChartSelectionMode.Category, true)]
    public void EverySelectedPointGetsAMarkerWithoutAllocation(ChartSelectionMode mode, bool both)
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new LineSeries { ItemsSource = Entries(10, 10, 10, 10), Color = Colors.Red, ShowMarkers = ChartVisibilityMode.Never });
        view.Series.Add(new LineSeries { ItemsSource = Entries(20, 20, 20, 20), Color = Colors.Lime, ShowMarkers = ChartVisibilityMode.Never });
        view.MultiSelectEnabled = true;
        view.SelectionMode = mode;
        using var first = view.Paint(360, 240);
        using var surface = SKSurface.Create(new SKImageInfo(720, 480));
        var idle = MeasureFrame(view, surface.Canvas);

        // Act
        view.SelectedItems = [view.Series[0].At(1), view.Series[1].At(2)];
        using var bitmap = view.Paint(360, 240);
        var selected = MeasureFrame(view, surface.Canvas);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal([false, true, both, false], Enumerable.Range(0, 4).Select(x => GetPixel(bitmap, layout.XAxis.ToPixel(x), layout.YAxis.ToPixel(10) - 3) == Red));
        Assert.Equal([false, both, true, false], Enumerable.Range(0, 4).Select(x => GetPixel(bitmap, layout.XAxis.ToPixel(x), layout.YAxis.ToPixel(20) - 3) == Lime));
        Assert.Equal(idle, selected);
    }

    private static SKColor GetPixel(SKBitmap bitmap, double x, double y) => bitmap.GetPixel((int)(x * Scale), (int)(y * Scale));

    private static byte GetPixelAlpha(SKBitmap bitmap, double x, double y) => GetPixel(bitmap, x, y).Alpha;

    private static long MeasureFrame(TestClamChartView view, SKCanvas canvas)
    {
        canvas.Save();
        canvas.Scale(Scale);
        view.Render(canvas, 360, 240);
        view.Render(canvas, 360, 240);
        var allocated = ChartAllocation.Measure(() =>
        {
            view.Render(canvas, 360, 240);
        });
        canvas.Restore();
        return allocated;
    }

    private static List<ChartEntry> Entries(params double[] values) =>
        [.. values.Select(static (value, index) => new ChartEntry($"C{index}", value))];

    private static RangeBarSeries RangeBars(params (double Low, double High)[] values) =>
        new()
        {
            ItemsSource = values.Select(static (value, index) => new ChartEntry($"C{index}", value.High, Target: value.Low)).ToList(),
            LowSelector = static x => ((ChartEntry)x).Target
        };

    private static List<ChartThreshold> Steps(double value) =>
        [new() { Color = Colors.Lime }, new() { Value = value, Color = Colors.Red }];

    private static TestClamChartView ThresholdChart(string? label)
    {
        var view = new TestClamChartView();
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 0, 100 } });
        view.Thresholds = [new ChartThreshold { Color = Colors.Lime }, new ChartThreshold { Value = 33, Color = Colors.Red, Label = label }];
        view.ThresholdsMode = ChartThresholdsMode.Lines;
        return view;
    }

    private static TestClamChartView DualAxisChart(ChartThresholdsMode mode, List<ChartThreshold> thresholds)
    {
        var view = new TestClamChartView();
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 0, 100 }, Color = Colors.Blue });
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 10, 0 }, YAxis = ChartAxisTarget.Secondary, Color = Colors.Gray });
        view.Thresholds = thresholds;
        view.ThresholdsMode = mode;
        return view;
    }

    private static TestClamChartView Scatter(ChartMarkerShape shape)
    {
        var view = new TestClamChartView { YAxis = new NumericAxis { GridLinesVisible = false } };
        view.Series.Add(new ScatterSeries { ItemsSource = new List<ChartPoint> { new(0, 0), new(10, 10), new(5, 4.3) }, MarkerSize = 20, MarkerShape = shape, Color = Colors.Blue });
        return view;
    }

    private static List<ChartPoint> BubblePoints() => [new(1, 11), new(5, 15), new(10, 20)];

    private static TestClamChartView Bars(params BarSeries[] series)
    {
        var view = new TestClamChartView();
        foreach (var item in series)
        {
            view.Series.Add(item);
        }

        return view;
    }

    private static SKRect GetBarBounds(TestClamChartView view, int seriesIndex, int index)
    {
        var layout = view.ChartLayout;
        var geometry = layout.Geometries[seriesIndex];
        var (from, to) = geometry.GetBarRange(geometry.X[index]);
        var along1 = (float)layout.XAxis.ToPixel(from);
        var along2 = (float)layout.XAxis.ToPixel(to);
        var across1 = (float)layout.YAxis.ToPixel(geometry.Start[index]);
        var across2 = (float)layout.YAxis.ToPixel(geometry.End[index]);
        return layout.Orientation == ChartOrientation.Vertical
            ? new SKRect(Math.Min(along1, along2), Math.Min(across1, across2), Math.Max(along1, along2), Math.Max(across1, across2))
            : new SKRect(Math.Min(across1, across2), Math.Min(along1, along2), Math.Max(across1, across2), Math.Max(along1, along2));
    }

    private static bool IsRed(SKColor color) => (color.Alpha > 128) && (color.Red > 200) && (color.Green < 100) && (color.Blue < 100);

    private static bool IsWhite(SKColor color) => (color.Alpha > 0) && (color.Red > 200) && (color.Green > 200) && (color.Blue > 200);

    private static bool IsDark(SKColor color) => (color.Alpha > 0) && (color.Red < 80) && (color.Green < 80) && (color.Blue < 80);

    private static bool IsPrimaryInk(SKColor color) =>
        (color.Alpha > 200) && (color.Red < 40) && (color.Green < 40) && (color.Blue < 40);

    private static SKRect ToSkRect(ChartRect bounds) =>
        new((float)bounds.X, (float)bounds.Y, (float)bounds.Right, (float)bounds.Bottom);

    private static bool IsInk(SKColor color) =>
        (color.Alpha > 0) && (color.Red < 160) && (Math.Abs(color.Red - color.Green) < 24) && (Math.Abs(color.Green - color.Blue) < 24);

    private static int CountText(SKBitmap bitmap, ChartRect bounds) =>
        CountPixels(bitmap, new SKRect((float)bounds.X, (float)bounds.Y, (float)bounds.Right, (float)bounds.Bottom), IsInk);

    private static TestClamChartView ZeroBars(BarSeries series, ChartDataLabelsMode mode, ChartOrientation orientation, double sign)
    {
        var view = new TestClamChartView { Orientation = orientation, DataLabelsMode = mode };
        series.Color = Colors.Red;
        series.ItemsSource = new List<ChartEntry> { new("A", 10 * sign), new("B", 5 * sign), new("C", 25 * sign), new("D", 0) };
        view.Series.Add(series);
        return view;
    }

    private static int CountPixels(SKBitmap bitmap, SKRect bounds, Func<SKColor, bool> predicate)
    {
        var count = 0;
        var left = Math.Max(0, (int)(bounds.Left * Scale));
        var right = Math.Min(bitmap.Width, (int)Math.Ceiling(bounds.Right * Scale));
        var top = Math.Max(0, (int)(bounds.Top * Scale));
        var bottom = Math.Min(bitmap.Height, (int)Math.Ceiling(bounds.Bottom * Scale));
        for (var y = top; y < bottom; y++)
        {
            for (var x = left; x < right; x++)
            {
                if (predicate(bitmap.GetPixel(x, y)))
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int CountVisiblePixels(SKBitmap bitmap)
    {
        var count = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).Alpha > 0)
                {
                    count++;
                }
            }
        }

        return count;
    }
}
