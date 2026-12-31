namespace ClamChart.Tests;

using System.Collections.ObjectModel;
using System.Globalization;

using ClamChart.Rendering;

using SkiaSharp;
using SkiaSharp.Views.Maui;

using static ClamChart.Tests.TestChartPixels;

public sealed class ClamChartViewRangeAreaTests
{
    private static readonly SKColor Blue = new(0, 0, 255);

    [Fact]
    public void TheDefaultsFitABand()
    {
        // Arrange & Act
        var series = new RangeAreaSeries();

        // Assert
        Assert.Equal(0.35, series.FillOpacity);
        Assert.Equal(ChartLineInterpolation.Linear, series.Interpolation);
        Assert.False(series.ConnectNulls);
        Assert.Null(series.MaxGap);
        Assert.Null(series.LowKey);
        Assert.Null(series.HighKey);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    [InlineData(Double.NaN)]
    public void AFillOpacityOutsideZeroToOneIsRefused(double value)
    {
        // Arrange
        var series = new RangeAreaSeries();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => series.FillOpacity = value);
    }

    [Fact]
    public void TheBandIsFilledBetweenTheLowAndTheHighValuesWithoutLines()
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20), (10, 20), (10, 20));

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var x = GetX(view, 0.5);
        Assert.Equal(0, GetAlpha(bitmap, x, GetY(view, 21)));
        Assert.Equal(89, GetAlpha(bitmap, x, GetY(view, 20) + 1));
        Assert.Equal(89, GetAlpha(bitmap, x, GetY(view, 15)));
        Assert.Equal(89, GetAlpha(bitmap, x, GetY(view, 10) - 1));
        Assert.Equal(0, GetAlpha(bitmap, x, GetY(view, 9)));
    }

    [Fact]
    public void TheBandDoesNotAddZeroToTheAxis()
    {
        // Arrange
        using var view = Chart(Band((100, 110), (102, 120)));

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.InRange(view.ChartLayout.YAxis.Scale.Minimum, 90, 100);
        Assert.InRange(view.ChartLayout.YAxis.Scale.Maximum, 120, 130);
    }

    [Fact]
    public void SwappedEndsAreTheSameBand()
    {
        // Arrange
        using var view = Bands(0, 30, (20, 10), (10, 20));
        using var expected = Bands(0, 30, (10, 20), (10, 20));

        // Act
        using var bitmap = view.Paint(360, 240);
        using var other = expected.Paint(360, 240);

        // Assert
        Assert.Equal(other.Bytes, bitmap.Bytes);
        Assert.Equal("10 – 20", view.GetTrackingText(0, 0).Text);
    }

    [Fact]
    public void SwappedEndsAreReportedByTheHighEnd()
    {
        // Arrange
        using var view = Bands(0, 30, (20, 10), (25, 12), (20, 10));
        view.Culture = CultureInfo.InvariantCulture;
        view.TrackballMode = ChartTrackballMode.Touch;
        List<double> taps = [];
        List<double> tracked = [];
        view.ItemTapped += (_, e) => taps.Add(e.Y);
        view.TooltipFormatter = x =>
        {
            tracked.Add(x.Y);
            return "row";
        };
        using var bitmap = view.Paint(360, 240);
        var point = new Point(GetX(view, 1), GetY(view, 15));

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
        view.HandleTouch(1, SKTouchAction.Released, point, 10);

        // Assert
        Assert.Equal([25d], taps);
        Assert.Equal([25d], tracked);
        Assert.Equal("3 points, max 25 (C1), min 10 (C0)", SemanticProperties.GetDescription(view));
    }

    [Theory]
    [InlineData(ChartSelectionMode.Item, false, ChartOrientation.Vertical)]
    [InlineData(ChartSelectionMode.Item, true, ChartOrientation.Vertical)]
    [InlineData(ChartSelectionMode.Category, false, ChartOrientation.Vertical)]
    [InlineData(ChartSelectionMode.Category, true, ChartOrientation.Horizontal)]
    public void TheSelectedPointIsMarkedAtBothEnds(ChartSelectionMode mode, bool multiple, ChartOrientation orientation)
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20), (12, 25), (10, 20), (10, 20));
        view.Orientation = orientation;
        view.AnimationEnabled = false;
        view.SelectionMode = mode;
        view.MultiSelectEnabled = multiple;
        using var before = view.Paint(360, 240);

        // Act
        foreach (var x in multiple ? new[] { 1, 2 } : [1])
        {
            var point = orientation == ChartOrientation.Vertical ? new Point(GetX(view, x), GetY(view, 15)) : new Point(GetY(view, 15), GetX(view, x));
            view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
            view.HandleTouch(1, SKTouchAction.Released, point, 10);
        }

        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal((false, false), GetMarks(before, view, 1, 12, 25));
        Assert.Equal((true, true), GetMarks(bitmap, view, 1, 12, 25));
        Assert.Equal((multiple, multiple), GetMarks(bitmap, view, 2, 10, 20));
        Assert.Equal((false, false), GetMarks(bitmap, view, 3, 10, 20));
    }

    [Fact]
    public void TheMarksOfTheSelectedPointGrow()
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20), (12, 25), (10, 20));
        var driver = new TestAnimationDriver();
        view.AnimationDriver = driver;
        view.EntranceAnimation = ChartEntranceAnimation.None;
        view.AnimationEasing = Easing.Linear;
        view.SelectionMode = ChartSelectionMode.Item;
        view.OnAttached();
        using var first = view.Paint(360, 240);
        var point = new Point(GetX(view, 1), GetY(view, 15));
        view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
        view.HandleTouch(1, SKTouchAction.Released, point, 10);

        // Act
        driver.Frame("ClamChartViewSelection", 0.1);
        using var early = view.Paint(360, 240);
        driver.Frame("ClamChartViewSelection", 1);
        using var late = view.Paint(360, 240);

        // Assert
        Assert.InRange(CountMark(early), 1, CountMark(late) - 20);

        int CountMark(SKBitmap bitmap) => CountPixels(bitmap, GetX(view, 1) - 6, GetY(view, 25) - 6, 12, 12, static x => x == Blue);
    }

    [Fact]
    public void APointWithoutANeighborIsMarkedAtBothEnds()
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20), (null, 20), (12, 25), (10, null), (10, 20), (10, 20));
        using var single = Bands(0, 30, (12, 25));
        using var hidden = Bands(0, 30, (12, 25));
        hidden.Series[0].IsVisible = false;

        // Act
        using var bitmap = view.Paint(360, 240);
        using var other = single.Paint(360, 240);
        using var empty = hidden.Paint(360, 240);

        // Assert
        Assert.Equal((true, true), GetMarks(bitmap, view, 0, 10, 20));
        Assert.Equal((false, false), GetMarks(bitmap, view, 1, 10, 20));
        Assert.Equal((true, true), GetMarks(bitmap, view, 2, 12, 25));
        Assert.Equal((false, false), GetMarks(bitmap, view, 4, 10, 20));
        Assert.Equal((false, false), GetMarks(bitmap, view, 5, 10, 20));
        Assert.Equal((true, true), GetMarks(other, single, 0, 12, 25));
        Assert.Equal((false, false), GetMarks(empty, hidden, 0, 12, 25));
    }

    [Fact]
    public void AHiddenPointWithoutANeighborLeavesTheOtherSeriesWhole()
    {
        // Arrange
        var band = Band((12, 25));
        band.IsVisible = false;
        using var view = Chart(new AreaSeries { ItemsSource = new List<ChartEntry> { new("C0", 30), new("C1", 30) }, FillOpacity = 1, Color = Colors.Red, ShowMarkers = ChartVisibilityMode.Never }, band);
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 30, GridLinesVisible = false };

        // Act
        using var hidden = view.Paint(360, 240);
        band.IsVisible = true;
        using var shown = view.Paint(360, 240);

        // Assert
        Assert.Equal(255, GetAlpha(hidden, GetX(view, 0) + 5, GetY(view, 12)));
        Assert.Equal(0, GetAlpha(shown, GetX(view, 0) + 5, GetY(view, 12)));
    }

    [Fact]
    public void APointWithoutANeighborIsDimmedByTheSelectionOfAnotherSeries()
    {
        // Arrange
        using var view = Chart(Band((12, 25)), new LineSeries { ItemsSource = new List<ChartEntry> { new("C0", 5), new("C1", 5) } });
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 30, GridLinesVisible = false };
        view.AnimationEnabled = false;
        view.SelectionMode = ChartSelectionMode.Item;
        using var before = view.Paint(360, 240);
        var point = new Point(GetX(view, 1), GetY(view, 5));

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
        view.HandleTouch(1, SKTouchAction.Released, point, 10);
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(255, GetAlpha(before, GetX(view, 0), GetY(view, 25)));
        Assert.InRange(GetAlpha(bitmap, GetX(view, 0), GetY(view, 25)), 85, 95);
    }

    [Fact]
    public void TheMarksOpenFromTheMiddleWithTheGrowEntrance()
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20), (null, null), (10, 20));
        var driver = new TestAnimationDriver();
        view.AnimationDriver = driver;
        view.EntranceAnimation = ChartEntranceAnimation.Grow;
        view.AnimationEasing = Easing.Linear;
        view.OnAttached();
        using var first = view.Paint(360, 240);

        // Act
        driver.Frame("ClamChartViewData", 0.8);
        using var bitmap = view.Paint(360, 240);

        // Assert
        var offset = 5 * (0.8 - 0.3) / 0.7;
        Assert.InRange(GetAlpha(bitmap, GetX(view, 2), GetY(view, 15 + offset)), 75, 95);
        Assert.InRange(GetAlpha(bitmap, GetX(view, 2), GetY(view, 15 - offset)), 75, 95);
        Assert.Equal(0, GetAlpha(bitmap, GetX(view, 2), GetY(view, 20)));
    }

    [Fact]
    public void APointWithoutANeighborIsColoredByTheThresholdOfEachEnd()
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20));
        view.Series[0].Thresholds.Add(new ChartThreshold { Value = 15, Color = Colors.Red });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(IsRed(GetPixel(bitmap, GetX(view, 0), GetY(view, 20))));
        Assert.True(IsBlue(GetPixel(bitmap, GetX(view, 0), GetY(view, 10))));
    }

    [Fact]
    public void ABandWithoutLowValuesShowsTheEmptyText()
    {
        // Arrange
        using var view = Chart(Band((null, 20), (null, 10)));
        using var empty = Chart();
        using var filled = Chart(Band((null, 20), (5, 10)));
        view.EmptyText = empty.EmptyText = filled.EmptyText = "No data";

        // Act
        using var bitmap = view.Paint(360, 240);
        using var expected = empty.Paint(360, 240);
        using var other = filled.Paint(360, 240);

        // Assert
        Assert.Equal(expected.Bytes, bitmap.Bytes);
        Assert.NotEqual(expected.Bytes, other.Bytes);
        Assert.Equal((true, true), GetMarks(other, filled, 1, 5, 10));
    }

    [Theory]
    [InlineData(null, 20d)]
    [InlineData(10d, null)]
    public void AMissingEndCutsTheBandUnlessNullsAreConnected(double? low, double? high)
    {
        // Arrange
        var series = Band((10, 20), (10, 20), (low, high), (10, 20), (10, 20));
        using var view = Chart(series);
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 30, GridLinesVisible = false };

        // Act
        using var cut = view.Paint(360, 240);
        series.ConnectNulls = true;
        using var connected = view.Paint(360, 240);

        // Assert
        Assert.Equal(89, GetAlpha(cut, GetX(view, 0.5), GetY(view, 15)));
        Assert.Equal(0, GetAlpha(cut, GetX(view, 1.5), GetY(view, 15)));
        Assert.Equal(0, GetAlpha(cut, GetX(view, 2.5), GetY(view, 15)));
        Assert.Equal(89, GetAlpha(cut, GetX(view, 3.5), GetY(view, 15)));
        Assert.Equal(89, GetAlpha(connected, GetX(view, 2), GetY(view, 15)));
    }

    [Fact]
    public void MaxGapCutsTheBand()
    {
        // Arrange
        var start = new DateTime(2026, 1, 1);
        var series = new RangeAreaSeries { ItemsSource = new List<Stamp> { new(start, 10, 20), new(start.AddHours(1), 10, 20), new(start.AddHours(5), 10, 20), new(start.AddHours(6), 10, 20) }, ValueAccessors = Stamp.Accessors, XKey = "Time", LowKey = "Low", HighKey = "High", MaxGap = TimeSpan.FromHours(2), Color = Colors.Blue };
        using var view = Chart(series);
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 30, GridLinesVisible = false };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var x = view.ChartLayout.Geometries[0].X.ToArray();
        Assert.Equal(89, GetAlpha(bitmap, GetX(view, (x[0] + x[1]) / 2), GetY(view, 15)));
        Assert.Equal(0, GetAlpha(bitmap, GetX(view, (x[1] + x[2]) / 2), GetY(view, 15)));
        Assert.Equal(89, GetAlpha(bitmap, GetX(view, (x[2] + x[3]) / 2), GetY(view, 15)));
    }

    [Theory]
    [InlineData(ChartLineInterpolation.StepAfter, 10, 20)]
    [InlineData(ChartLineInterpolation.StepBefore, 20, 30)]
    public void StepsApplyToBothEdges(ChartLineInterpolation interpolation, double low, double high)
    {
        // Arrange
        var series = Band((10, 20), (20, 30));
        series.Interpolation = interpolation;
        using var view = Chart(series);
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 40, GridLinesVisible = false };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var x = GetX(view, 0.5);
        Assert.Equal(0, GetAlpha(bitmap, x, GetY(view, low - 1)));
        Assert.Equal(89, GetAlpha(bitmap, x, GetY(view, low + 1)));
        Assert.Equal(89, GetAlpha(bitmap, x, GetY(view, high - 1)));
        Assert.Equal(0, GetAlpha(bitmap, x, GetY(view, high + 1)));
    }

    [Fact]
    public void AHorizontalChartFillsTheBandAlongTheValues()
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20), (10, 20));
        view.Orientation = ChartOrientation.Horizontal;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var y = view.ChartLayout.XAxis.ToPixel(0.5);
        Assert.Equal(0, GetAlpha(bitmap, GetY(view, 9), y));
        Assert.Equal(89, GetAlpha(bitmap, GetY(view, 15), y));
        Assert.Equal(0, GetAlpha(bitmap, GetY(view, 21), y));
    }

    [Fact]
    public void ANegativeBandIsFilledAwayFromZero()
    {
        // Arrange
        using var view = Bands(-30, 30, (-20, -10), (-20, -10));

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var x = GetX(view, 0.5);
        Assert.Equal(89, GetAlpha(bitmap, x, GetY(view, -15)));
        Assert.Equal(0, GetAlpha(bitmap, x, GetY(view, -5)));
        Assert.Equal(0, GetAlpha(bitmap, x, GetY(view, 5)));
    }

    [Fact]
    public void ABandThatLeavesTheAxisIsCutAtThePlot()
    {
        // Arrange
        using var view = Bands(12, 18, (10, 20), (10, 20));

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var plot = view.ChartLayout.PlotBounds;
        var x = GetX(view, 0.5);
        Assert.Equal(89, GetAlpha(bitmap, x, plot.Y + 1));
        Assert.Equal(89, GetAlpha(bitmap, x, plot.Bottom - 2));
        Assert.Equal(0, GetAlpha(bitmap, x, plot.Y - 2));
    }

    [Fact]
    public void TheBandUsesItsOwnAxis()
    {
        // Arrange
        var series = Band((10, 20), (10, 20));
        series.YAxis = ChartAxisTarget.Secondary;
        using var view = Chart(new LineSeries { ItemsSource = new List<double> { 1000, 1000 }, Color = Colors.Red }, series);
        view.SecondaryYAxis = new NumericAxis { Minimum = 0, Maximum = 30 };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(89, GetAlpha(bitmap, GetX(view, 0.5) + 2, view.ChartLayout.SecondaryYAxis.ToPixel(12)));
        Assert.Equal(0, GetAlpha(bitmap, GetX(view, 0.5) + 2, view.ChartLayout.SecondaryYAxis.ToPixel(23)));
    }

    [Fact]
    public void TheGradientModeAndTheStackModeDoNotChangeTheBand()
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20), (10, 20));
        using var other = Bands(0, 30, (10, 20), (10, 20));
        other.FillMode = ChartFillMode.Gradient;
        other.StackMode = ChartStackMode.Percent;

        // Act
        using var bitmap = view.Paint(360, 240);
        using var changed = other.Paint(360, 240);

        // Assert
        Assert.Equal(bitmap.Bytes, changed.Bytes);
    }

    [Fact]
    public void ThresholdsColorTheBandByItsHeight()
    {
        // Arrange
        var series = Band((10, 20), (10, 20));
        series.Thresholds.Add(new ChartThreshold { Value = 15, Color = Colors.Red });
        using var view = Chart(series);
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 30, GridLinesVisible = false };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var x = GetX(view, 0.5);
        Assert.True(IsRed(GetPixel(bitmap, x, GetY(view, 18))));
        Assert.True(IsBlue(GetPixel(bitmap, x, GetY(view, 12))));
        Assert.Equal(89, GetAlpha(bitmap, x, GetY(view, 18)));
    }

    [Fact]
    public void TheTooltipShowsBothEndsAndThePlotMarksBoth()
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20), (12, 25), (10, 20));
        view.TrackballMode = ChartTrackballMode.Touch;
        view.TooltipVisible = false;
        using var before = view.Paint(360, 240);

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, new Point(GetX(view, 1), GetY(view, 5)), 0);
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(view.IsTracking);
        Assert.Equal("12 – 25", view.GetTrackingText(0, 1).Text);
        Assert.Equal(Blue, GetPixel(bitmap, GetX(view, 1) + 2, GetY(view, 25)));
        Assert.Equal(Blue, GetPixel(bitmap, GetX(view, 1) + 2, GetY(view, 12)));
        Assert.Equal(89, GetAlpha(bitmap, GetX(view, 1) + 3, GetY(view, 18)));
    }

    [Theory]
    [InlineData(15, 1)]
    [InlineData(5, -1)]
    [InlineData(25, -1)]
    public void ATapInsideTheBandSelectsTheNearestPoint(double value, int index)
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20), (10, 20), (10, 20));
        List<ChartItemEventArgs> taps = [];
        view.ItemTapped += (_, e) => taps.Add(e);
        using var bitmap = view.Paint(360, 240);
        var point = new Point(GetX(view, 1) + 5, GetY(view, value));

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
        view.HandleTouch(1, SKTouchAction.Released, point, 10);

        // Assert
        Assert.Equal(index < 0 ? [] : [(index, 20d)], taps.Select(static x => (x.Index, x.Y)));
    }

    [Fact]
    public void TheBandHasNoDataLabels()
    {
        // Arrange
        using var view = Bands(0, 30, (10, 20), (10, 20));
        view.DataLabelsMode = ChartDataLabelsMode.All;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Empty(view.ChartLayout.DataLabels);
    }

    [Fact]
    public void TheLegendMarksTheBandWithADotAndHidesIt()
    {
        // Arrange
        using var view = Chart(Band((10, 20), (10, 20)), Band((1, 2), (1, 2)));
        view.Series[0].Title = "A";
        view.Series[1].Title = "B";
        view.LegendToggleEnabled = true;
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 30, GridLinesVisible = false };
        using var before = view.Paint(360, 240);
        var item = view.ChartLayout.Legend.Items[0];
        var point = new Point(item.Bounds.CenterX, item.Bounds.CenterY);

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
        view.HandleTouch(1, SKTouchAction.Released, point, 10);
        using var after = view.Paint(360, 240);

        // Assert
        Assert.Equal(8, item.Marker.Width);
        Assert.Equal(89, GetAlpha(before, GetX(view, 0.5), GetY(view, 15)));
        Assert.False(view.Series[0].IsVisible);
        Assert.Equal(0, GetAlpha(after, GetX(view, 0.5), GetY(view, 15)));
    }

    [Fact]
    public void TheSummaryUsesTheLowEnd()
    {
        // Arrange
        using var view = Bands(0, 30, (12, 25), (8, 18));
        view.Culture = CultureInfo.InvariantCulture;
        view.Series[0].Title = "Temp";

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal("Temp: 2 points, max 25 (C0), min 8 (C1)", SemanticProperties.GetDescription(view));
    }

    [Theory]
    [InlineData(false, ChartOrientation.Vertical)]
    [InlineData(true, ChartOrientation.Vertical)]
    [InlineData(false, ChartOrientation.Horizontal)]
    [InlineData(true, ChartOrientation.Horizontal)]
    public void DownsamplingKeepsTheLowestAndTheHighestValues(bool inverted, ChartOrientation orientation)
    {
        // Arrange
        var values = Enumerable.Range(0, 20000).Select(static i => new Range(i, i == 7001 ? 2 : 10, i == 13001 ? 28 : 20)).ToList();
        using var view = Chart(new RangeAreaSeries { ItemsSource = values, ValueAccessors = Range.Accessors, XKey = "X", LowKey = "Low", HighKey = "High", Color = Colors.Blue, FillOpacity = 1 });
        view.Orientation = orientation;
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 30, GridLinesVisible = false, IsInversed = inverted };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(HasInk(bitmap, view, 7001, 4));
        Assert.True(HasInk(bitmap, view, 13001, 26));
        Assert.False(HasInk(bitmap, view, 13001, 4));
        Assert.False(HasInk(bitmap, view, 7001, 26));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheDownsamplerKeepsTheEndsTheGapsAndTheExtremes(bool descending)
    {
        // Arrange
        var sign = descending ? -1 : 1;
        var along = Enumerable.Range(0, 1000).Select(static i => i * 0.01f).ToArray();
        var high = Enumerable.Range(0, 1000).Select(i => sign * (i == 321 ? 99f : 20f)).ToArray();
        var low = Enumerable.Range(0, 1000).Select(i => sign * (i == 777 ? -99f : 10f)).ToArray();
        low[500] = Single.NaN;

        // Act
        var count = RangeDownsampler.Reduce(along, high, low, 1000, descending);

        // Assert
        Assert.InRange(count, 10, 60);
        Assert.Equal(0, along[0]);
        Assert.Equal(9.99f, along[count - 1]);
        Assert.Contains(sign * 99f, high[..count]);
        Assert.Contains(sign * -99f, low[..count]);
        Assert.Single(low[..count], Single.IsNaN);
        Assert.Equal(along[..count].Order(), along[..count]);
        Assert.Equal(count, along[..count].Distinct().Count());
    }

    [Fact]
    public void AFewPointsAreNotReduced()
    {
        // Arrange
        float[] along = [0, 0.1f, 0.2f, 0.3f];
        float[] high = [5, 6, 7, 8];
        float[] low = [1, 2, 3, 4];

        // Act
        var count = RangeDownsampler.Reduce(along, high, low, 4, false);

        // Assert
        Assert.Equal(4, count);
        Assert.Equal([5, 6, 7, 8], high);
        Assert.Equal([1, 2, 3, 4], low);
    }

    [Fact]
    public void UpdatesMoveBothEdges()
    {
        // Arrange
        var items = new ObservableCollection<Range> { new(0, 10, 20), new(1, 10, 20) };
        using var view = Chart(new RangeAreaSeries { ItemsSource = items, ValueAccessors = Range.Accessors, XKey = "X", LowKey = "Low", HighKey = "High" });
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 40 };
        var driver = new TestAnimationDriver();
        view.AnimationDriver = driver;
        view.EntranceAnimation = ChartEntranceAnimation.None;
        view.AnimationEasing = Easing.Linear;
        view.OnAttached();
        using var first = view.Paint(360, 240);

        // Act
        items[1] = new Range(1, 20, 40);
        using var changed = view.Paint(360, 240);
        driver.Frame("ClamChartViewData", 0.5);

        // Assert
        var display = view.Interpolator.GetGeometry(view.ChartLayout, 0);
        Assert.Equal(15, display.Start[1], 9);
        Assert.Equal(30, display.End[1], 9);
    }

    [Fact]
    public void DrawingTheBandDoesNotAllocateMoreThanAnArea()
    {
        // Arrange
        using var band = Bands(0, 30, (10, 20), (12, 22), (10, 20));
        using var area = Chart(new AreaSeries { ItemsSource = Items((10, 20), (12, 22), (10, 20)), ValueAccessors = Range.Accessors, YKey = "High", Color = Colors.Blue, Thickness = 0, ShowMarkers = ChartVisibilityMode.Never });
        area.YAxis = new NumericAxis { Minimum = 0, Maximum = 30, GridLinesVisible = false };
        using var first = band.Paint(360, 240);
        using var second = area.Paint(360, 240);

        // Act
        var allocated = MeasurePaint(band);
        var expected = MeasurePaint(area);

        // Assert
        Assert.InRange(allocated, 0, expected);
    }

    private static bool HasInk(SKBitmap bitmap, TestClamChartView view, double x, double y)
    {
        var along = GetX(view, x);
        var across = GetY(view, y);
        return view.Orientation == ChartOrientation.Vertical
            ? CountPixels(bitmap, along - 1.5, across, 3, 0.5, static c => c.Alpha > 0) > 0
            : CountPixels(bitmap, across, along - 1.5, 0.5, 3, static c => c.Alpha > 0) > 0;
    }

    private static (bool Low, bool High) GetMarks(SKBitmap bitmap, TestClamChartView view, double x, double low, double high)
    {
        return (IsMarked(low), IsMarked(high));

        bool IsMarked(double value) =>
            GetPixel(bitmap, view.Orientation == ChartOrientation.Vertical ? GetX(view, x) : GetY(view, value), view.Orientation == ChartOrientation.Vertical ? GetY(view, value) : GetX(view, x)) == Blue;
    }

    private static bool IsRed(SKColor color) => (color.Red > 200) && (color.Blue < 60);

    private static bool IsBlue(SKColor color) => (color.Blue > 200) && (color.Red < 60);

    private static double GetX(TestClamChartView view, double value) => view.ChartLayout.XAxis.ToPixel(value);

    private static double GetY(TestClamChartView view, double value) => view.ChartLayout.YAxis.ToPixel(value);

    private static TestClamChartView Bands(double minimum, double maximum, params (double? Low, double? High)[] values)
    {
        var view = Chart(Band(values));
        view.YAxis = new NumericAxis { Minimum = minimum, Maximum = maximum, GridLinesVisible = false };
        return view;
    }

    private static RangeAreaSeries Band(params (double? Low, double? High)[] values) =>
        new() { ItemsSource = Items(values), ValueAccessors = Range.Accessors, XKey = "Name", LowKey = "Low", HighKey = "High", Color = Colors.Blue };

    private static List<Range> Items(params (double? Low, double? High)[] values) =>
        [.. values.Select(static (x, i) => new Range(i, x.Low, x.High, $"C{i}"))];

    private static TestClamChartView Chart(params ChartSeries[] series)
    {
        var view = new TestClamChartView();
        foreach (var item in series)
        {
            view.Series.Add(item);
        }

        return view;
    }

    private sealed record Range(double X, double? Low, double? High, string? Name = null)
    {
        public static ChartAccessorCollection<Range> Accessors { get; } = new() { { "X", static x => x.X }, { "Low", static x => x.Low }, { "High", static x => x.High }, { "Name", static x => x.Name } };
    }

    private sealed record Stamp(DateTime Time, double Low, double High)
    {
        public static ChartAccessorCollection<Stamp> Accessors { get; } = new() { { "Time", static x => x.Time }, { "Low", static x => x.Low }, { "High", static x => x.High } };
    }
}
