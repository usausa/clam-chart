namespace ClamChart.Tests;

using SkiaSharp;

public sealed class ClamRadarChartViewGapTests
{
    private const float Scale = 2;

    private const double Missing = Double.NaN;

    private static readonly SKColor Blue = new(0x2A, 0x78, 0xD6);

    private static readonly SKColor Orange = new(0xEB, 0x68, 0x34);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingValueCutsTheLineAndTheFillUnlessTheyAreConnected(bool connect)
    {
        // Arrange
        using var view = Chart(Series("First", connect, 10, Missing, 10, 10, 10, 10));

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        Assert.Equal(connect, At(view, bitmap, 0.2165, -0.625) == Blue);
        Assert.Equal(connect, At(view, bitmap, 0.2, -0.2).Alpha > 0);
        Assert.Equal(Blue, At(view, bitmap, 0.433, 0.75));
        Assert.Equal(Blue, At(view, bitmap, -0.433, -0.75));
        Assert.InRange(At(view, bitmap, 0.2, 0.2).Alpha, 36, 40);
        Assert.InRange(At(view, bitmap, -0.2, -0.2).Alpha, 36, 40);
    }

    [Fact]
    public void ItemThatIsNotInTheDataCutsTheSeries()
    {
        // Arrange
        var second = new RadarSeries { Title = "Second", ItemsSource = "ACDEF".Select(static name => new ChartEntry(name.ToString(), 10)).ToList() };
        using var view = Chart(Series("First", false, 1, 1, 1, 1, 1, 1), second);

        // Act
        using var cut = view.Paint(300, 300);
        second.ConnectNulls = true;
        using var connected = view.Paint(300, 300);

        // Assert
        Assert.NotEqual(Orange, At(view, cut, 0.2165, -0.625));
        Assert.Equal(Orange, At(view, cut, 0.433, 0.75));
        Assert.Equal(Orange, At(view, connected, 0.2165, -0.625));
    }

    [Fact]
    public void EachRunOfValuesHasItsOwnShape()
    {
        // Arrange
        using var view = Chart(Series("First", false, 10, 10, Missing, 10, 10, Missing));

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        Assert.Equal(Blue, At(view, bitmap, 0.433, -0.75));
        Assert.Equal(Blue, At(view, bitmap, -0.433, 0.75));
        Assert.InRange(At(view, bitmap, 0.1, -0.3).Alpha, 36, 40);
        Assert.InRange(At(view, bitmap, -0.1, 0.3).Alpha, 36, 40);
        Assert.Equal(0, At(view, bitmap, 0.2, 0.2).Alpha);
        Assert.Equal(0, At(view, bitmap, -0.2, -0.2).Alpha);
        Assert.Equal(0, At(view, bitmap, 0.3, -0.13).Alpha);
    }

    [Fact]
    public void ValueBetweenMissingValuesIsMarked()
    {
        // Arrange
        using var view = Chart(Series("First", false, 10, Missing, 5, Missing, 10, 10));
        view.Maximum = 10;

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        var offset = 3 / view.ChartLayout.Radius;
        Assert.Equal(Blue, At(view, bitmap, 0.433, 0.25));
        Assert.Equal(Blue, At(view, bitmap, 0.433 + offset, 0.25));
        Assert.Equal(Blue, At(view, bitmap, 0.433 - offset, 0.25));
        Assert.NotEqual(Blue, At(view, bitmap, 0.433 + (offset * 2), 0.25));
        Assert.NotEqual(Blue, At(view, bitmap, -0.866 + offset, 0.5));
    }

    [Fact]
    public void MarkOfASingleValueFadesWithItsSeries()
    {
        // Arrange
        var second = Series("Second", false, 5, 5, 5, 5, 5, 5);
        using var view = Chart(Series("First", false, Missing, Missing, 10, Missing, Missing, Missing), second);
        view.SelectionMode = ChartSelectionMode.Item;
        view.SelectedItems = [second.At(5)];

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        Assert.InRange(At(view, bitmap, 0.866, 0.5).Alpha, 60, 180);
    }

    [Fact]
    public void FramesWithCutSeriesDoNotAllocate()
    {
        // Arrange
        using var view = Chart(Series("First", false, 10, Missing, 5, Missing, 10, 10), Series("Second", false, 10, 10, Missing, 5, 5, 5));
        using var first = view.Paint(300, 300);
        using var surface = SKSurface.Create(new SKImageInfo(600, 600));

        // Act
        var allocated = MeasureFrame(view, surface.Canvas);

        // Assert
        Assert.Equal(0, allocated);
    }

    private static TestClamRadarChartView Chart(params RadarSeries[] series)
    {
        var view = new TestClamRadarChartView { LegendVisible = false };
        foreach (var item in series)
        {
            view.Series.Add(item);
        }

        return view;
    }

    private static RadarSeries Series(string title, bool connect, params double[] values) =>
        new() { Title = title, ConnectNulls = connect, ItemsSource = values.Select(static (value, index) => new ChartEntry(((char)('A' + index)).ToString(), value)).ToList() };

    private static SKColor At(TestClamRadarChartView view, SKBitmap bitmap, double x, double y)
    {
        var layout = view.ChartLayout;
        return bitmap.GetPixel((int)((layout.CenterX + (layout.Radius * x)) * Scale), (int)((layout.CenterY + (layout.Radius * y)) * Scale));
    }

    private static long MeasureFrame(TestClamRadarChartView view, SKCanvas canvas)
    {
        canvas.Save();
        canvas.Scale(Scale);
        view.Render(canvas, 300, 300);
        view.Render(canvas, 300, 300);
        var allocated = ChartAllocation.Measure(() =>
        {
            view.Render(canvas, 300, 300);
        });
        canvas.Restore();
        return allocated;
    }
}
