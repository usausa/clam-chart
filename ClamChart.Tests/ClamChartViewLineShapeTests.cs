namespace ClamChart.Tests;

using SkiaSharp;

public sealed class ClamChartViewLineShapeTests
{
    private const float Scale = 2;

    [Fact]
    public void ASmoothLineCurvesWhereXIncreasesEvenWhenItGoesBackLater()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Series.Add(new LineSeries { ItemsSource = new List<ChartPoint> { new(0, 0), new(2, 1), new(3, 4), new(1, 5) }, Color = Colors.Lime, Interpolation = ChartLineInterpolation.Smooth, ShowMarkers = ChartVisibilityMode.Never });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(1);
        Assert.Equal(0, GetPixel(bitmap, x, layout.YAxis.ToPixel(0.5)).Alpha);
        Assert.Equal(255, GetPixel(bitmap, x, layout.YAxis.ToPixel(0.392)).Alpha);
    }

    [Fact]
    public void TheBottomOfAStackedAreaFollowsTheSmoothLineBelow()
    {
        // Arrange
        using var view = Stack(ChartLineInterpolation.Smooth, [new(0, 0), new(1, 2), new(2, 1)], [new(0, 1), new(1, 1), new(2, 1)]);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(0.5);
        Assert.Equal(0, GetPixel(bitmap, x, layout.YAxis.ToPixel(1.12)).Alpha);
        Assert.Equal(255, GetPixel(bitmap, x, layout.YAxis.ToPixel(1.4)).Alpha);
    }

    [Fact]
    public void TheBottomOfAStackedAreaTakesTheCornersOfASteppedLineBelow()
    {
        // Arrange
        using var view = Stack(ChartLineInterpolation.StepAfter, [new(0, 0), new(1, 2), new(2, 1)], [new(0, 1), new(1, 1), new(2, 1)]);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(255, GetPixel(bitmap, layout.XAxis.ToPixel(0.5), layout.YAxis.ToPixel(0.5)).Alpha);
        Assert.Equal(0, GetPixel(bitmap, layout.XAxis.ToPixel(1.5), layout.YAxis.ToPixel(1.75)).Alpha);
        Assert.Equal(255, GetPixel(bitmap, layout.XAxis.ToPixel(1.5), layout.YAxis.ToPixel(2.2)).Alpha);
    }

    [Fact]
    public void ASegmentOverPointsOfTheLineBelowThatAreNotNeighborsKeepsItsOwnShape()
    {
        // Arrange
        using var view = Stack(ChartLineInterpolation.StepAfter, [new(0, 0), new(1, 2), new(2, 1)], [new(0, 1), new(2, 1)]);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(1);
        Assert.Equal(0, GetPixel(bitmap, x, layout.YAxis.ToPixel(0.3)).Alpha);
        Assert.Equal(255, GetPixel(bitmap, x, layout.YAxis.ToPixel(1)).Alpha);
    }

    [Fact]
    public void AStackedAreaOverALineOfTheSameShapeKeepsItsShape()
    {
        // Arrange
        using var view = Stack(ChartLineInterpolation.Linear, [new(0, 0), new(1, 2), new(2, 1)], [new(0, 1), new(1, 1), new(2, 1)]);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.XAxis.ToPixel(0.5);
        Assert.Equal(0, GetPixel(bitmap, x, layout.YAxis.ToPixel(0.9)).Alpha);
        Assert.Equal(255, GetPixel(bitmap, x, layout.YAxis.ToPixel(1.1)).Alpha);
    }

    [Fact]
    public void ASegmentWhoseBottomIsHeldAtTheEdgeOfThePlotKeepsItsOwnShape()
    {
        // Arrange
        using var view = Stack(ChartLineInterpolation.Smooth, [new(0, 3), new(1, 2), new(2, 3)], [new(0, 1), new(1, 1), new(2, 1)]);
        view.YAxis = new NumericAxis { Minimum = 0, Maximum = 1.5 };

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(0, GetPixel(bitmap, layout.XAxis.ToPixel(0.5), layout.YAxis.ToPixel(1.42)).Alpha);
    }

    private static TestClamChartView Stack(ChartLineInterpolation lower, IEnumerable<ChartPoint> lowerPoints, IEnumerable<ChartPoint> upperPoints)
    {
        var view = new TestClamChartView();
        view.Series.Add(new AreaSeries { ItemsSource = lowerPoints, StackGroup = "total", Interpolation = lower, FillOpacity = 0, Thickness = 0, ShowMarkers = ChartVisibilityMode.Never });
        view.Series.Add(new AreaSeries { ItemsSource = upperPoints, StackGroup = "total", Color = Colors.Lime, FillOpacity = 1, Thickness = 0, ShowMarkers = ChartVisibilityMode.Never });
        return view;
    }

    private static SKColor GetPixel(SKBitmap bitmap, double x, double y) => bitmap.GetPixel((int)(x * Scale), (int)(y * Scale));
}
