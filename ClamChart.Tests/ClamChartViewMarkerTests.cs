namespace ClamChart.Tests;

using SkiaSharp;

public sealed class ClamChartViewMarkerTests
{
    private const float Scale = 2;

    [Fact]
    public void ASparseLineMarksEveryPoint()
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = Flat(3), Color = Colors.Lime });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(255, GetMarkerAlpha(view, bitmap, 0));
        Assert.Equal(255, GetMarkerAlpha(view, bitmap, 1));
    }

    [Fact]
    public void ADenseLineHasNoMarkers()
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = Flat(200), Color = Colors.Lime });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(0, GetMarkerAlpha(view, bitmap, 100));
        Assert.Equal(0, GetMarkerAlpha(view, bitmap, 199));
    }

    [Fact]
    public void ADenseLineStillMarksItsIsolatedPoints()
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = Isolated(), Color = Colors.Lime });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(255, GetMarkerAlpha(view, bitmap, 100));
        Assert.Equal(0, GetMarkerAlpha(view, bitmap, 104));
        Assert.Equal(255, GetMarkerAlpha(view, bitmap, 199));
    }

    [Fact]
    public void GapsCountTowardTheDensity()
    {
        // Arrange
        var values = Enumerable.Range(0, 52).Select(static i => i % 10 < 2 ? 5d : Double.NaN).ToList();
        using var view = Chart(new LineSeries { ItemsSource = values, Color = Colors.Lime });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(0, GetMarkerAlpha(view, bitmap, 10));
    }

    [Fact]
    public void OnlyThePointsInViewCountTowardTheDensity()
    {
        // Arrange
        var points = Enumerable.Range(0, 11).Select(static i => new ChartPoint(i, 5)).Concat(Enumerable.Range(1, 200).Select(static i => new ChartPoint(10 + (i * 0.1), 5))).ToList();
        using var view = Chart(new LineSeries { ItemsSource = points, Color = Colors.Lime });
        view.XAxis = new NumericAxis { Minimum = 0, Maximum = 10, GridLinesVisible = false };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(255, GetMarkerAlpha(view, bitmap, 5));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NeverHidesEvenTheIsolatedPoints(bool live)
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = Isolated(), Color = Colors.Lime, ShowMarkers = ChartVisibilityMode.Never, LiveIndicatorVisible = live });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(0, GetMarkerAlpha(view, bitmap, 100));
    }

    [Fact]
    public void AlwaysMarksEveryPointOfADenseLine()
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = Flat(200), Color = Colors.Lime, ShowMarkers = ChartVisibilityMode.Always });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(255, GetMarkerAlpha(view, bitmap, 100));
    }

    [Theory]
    [InlineData(2d, 255)]
    [InlineData(4d, 0)]
    public void TheSpacingThatShowsTheMarkersGrowsWithTheThickness(double thickness, int alpha)
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = Flat(19), Color = Colors.Lime, Thickness = thickness });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var axis = view.ChartLayout.XAxis;
        Assert.InRange(axis.ToPixel(1) - axis.ToPixel(0), 15, 21);
        Assert.Equal(alpha, GetMarkerAlpha(view, bitmap, 9));
    }

    [Fact]
    public void CompactDensityKeepsEveryMarker()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.YAxis = new NumericAxis { GridLinesVisible = false };
        view.Series.Add(new LineSeries { ItemsSource = Flat(3), Color = Colors.Lime });

        // Act
        using var bitmap = view.Paint(300, 150);

        // Assert
        Assert.Equal(ChartDensity.Compact, view.EffectiveDensity);
        Assert.Equal(255, GetMarkerAlpha(view, bitmap, 1));
    }

    [Fact]
    public void TheSelectedPointIsMarkedEvenWhenMarkersAreNever()
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = new List<ChartEntry> { new("A", 5), new("B", 5), new("C", 5) }, Color = Colors.Lime, ShowMarkers = ChartVisibilityMode.Never });
        view.SelectionMode = ChartSelectionMode.Item;
        view.Select(1);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(255, GetMarkerAlpha(view, bitmap, 1));
        Assert.Equal(0, GetMarkerAlpha(view, bitmap, 2));
    }

    [Theory]
    [InlineData(true, 255)]
    [InlineData(false, 0)]
    public void TheLiveIndicatorDrawsTheLastPointWhenItHasNoMarker(bool live, int alpha)
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = Flat(200), Color = Colors.Lime, LiveIndicatorVisible = live });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(alpha, GetCenterAlpha(view, bitmap, 199));
    }

    [Fact]
    public void TheLiveIndicatorLeavesAMarkedLastPointToTheMarker()
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = Flat(3), Color = Color.FromRgba(0, 255, 0, 128), LiveIndicatorVisible = true });
        view.MarkerKnockout = 0;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.InRange(GetCenterAlpha(view, bitmap, 2), 120, 136);
    }

    [Fact]
    public void TheLiveDotCutsTheLine()
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = Flat(200), Color = Colors.Lime, LiveIndicatorVisible = true });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(layout.Geometries[0].X[199]) - 5;
        var y = layout.YAxis.ToPixel(5);
        Assert.Equal(0, bitmap.GetPixel((int)(x * Scale), (int)(y * Scale)).Alpha);
    }

    [Fact]
    public void APointOutsideThePlotGetsNoMarker()
    {
        // Arrange
        using var view = Chart(new LineSeries { ItemsSource = new List<double> { 5, 5, 100 }, Color = Colors.Lime, ShowMarkers = ChartVisibilityMode.Always });
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 10, GridLinesVisible = false };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(layout.Geometries[0].X[2]);
        Assert.True(layout.PlotBounds.Y > 4);
        Assert.Equal(0, bitmap.GetPixel((int)(x * Scale), (int)(3 * Scale)).Alpha);
    }

    [Fact]
    public void ANearbyMarkerDoesNotCutTheLiveDot()
    {
        // Arrange
        var values = Flat(200);
        values[194] = Double.NaN;
        values[196] = Double.NaN;
        using var view = Chart(new LineSeries { ItemsSource = values, Color = Colors.Lime, LiveIndicatorVisible = true });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var marker = layout.XAxis.ToPixel(layout.Geometries[0].X[195]);
        var live = layout.XAxis.ToPixel(layout.Geometries[0].X[199]);
        var y = layout.YAxis.ToPixel(5) - 2;
        Assert.InRange(live - marker, 5, 8);
        Assert.Equal(255, bitmap.GetPixel((int)((marker + 4.5) * Scale), (int)(y * Scale)).Alpha);
    }

    private static TestClamChartView Chart(LineSeries series)
    {
        var view = new TestClamChartView { Density = ChartDensity.Full, YAxis = new NumericAxis { GridLinesVisible = false } };
        view.Series.Add(series);
        return view;
    }

    private static List<double> Flat(int count) => Enumerable.Repeat(5d, count).ToList();

    private static List<double> Isolated()
    {
        var values = Flat(200);
        values[99] = Double.NaN;
        values[101] = Double.NaN;
        values[198] = Double.NaN;
        return values;
    }

    private static byte GetMarkerAlpha(TestClamChartView view, SKBitmap bitmap, int index) => GetAlpha(view, bitmap, index, 3);

    private static byte GetCenterAlpha(TestClamChartView view, SKBitmap bitmap, int index) => GetAlpha(view, bitmap, index, 2);

    private static byte GetAlpha(TestClamChartView view, SKBitmap bitmap, int index, double above)
    {
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(layout.Geometries[0].X[index]);
        var y = layout.YAxis.ToPixel(5) - above;
        return bitmap.GetPixel((int)(x * Scale), (int)(y * Scale)).Alpha;
    }
}
