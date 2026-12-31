namespace ClamChart.Tests;

using System.Collections.ObjectModel;

using SkiaSharp;

using static ClamChart.Tests.TestChartPixels;

public sealed class ClamChartViewColorKeyTests
{
    private static readonly SKColor Blue = new(0, 0, 255);
    private static readonly SKColor Red = new(255, 0, 0);
    private static readonly SKColor Lime = new(0, 255, 0);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BarsAreColoredByTheOtherValue(bool selector)
    {
        // Arrange
        var series = Bars(new Item("A", 50, -5), new Item("B", 5, 20), new Item("C", 50, null), new Item("D", 50, Double.NaN));
        series.ColorKey = selector ? null : "Rate";
        series.ColorSelector = selector ? static x => ((Item)x).Rate : null;
        using var view = Chart(series);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Red, GetBar(bitmap, view, 0));
        Assert.Equal(Lime, GetBar(bitmap, view, 1));
        Assert.Equal(Blue, GetBar(bitmap, view, 2));
        Assert.Equal(Blue, GetBar(bitmap, view, 3));
    }

    [Theory]
    [InlineData(ChartFillMode.Solid, null)]
    [InlineData(ChartFillMode.Gradient, null)]
    [InlineData(ChartFillMode.Gradient, Double.PositiveInfinity)]
    public void ABarWithoutTheOtherValueKeepsItsColorUnderASingleStep(ChartFillMode mode, double? missing)
    {
        // Arrange
        var series = Bars(new Item("A", 50, -5), new Item("B", 50, missing));
        series.Thresholds.RemoveAt(1);
        series.ColorKey = "Rate";
        series.FillMode = mode;
        using var view = Chart(series);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Red, GetBar(bitmap, view, 0));
        Assert.Equal(Blue, GetBar(bitmap, view, 1));
    }

    [Fact]
    public void ASingleStepKeepsTheGradientWhenEveryBarHasTheOtherValue()
    {
        // Arrange
        var series = Bars(new Item("A", 50, -5), new Item("B", Double.NaN, null));
        series.Thresholds.RemoveAt(1);
        series.ColorKey = "Rate";
        series.FillMode = ChartFillMode.Gradient;
        using var view = Chart(series);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var color = GetBar(bitmap, view, 0);
        Assert.True((color.Red > 250) && (color.Blue == 0) && (color.Alpha < 220));
    }

    [Fact]
    public void WithoutTheKeyTheBarsAreColoredByTheirValue()
    {
        // Arrange
        using var view = Chart(Bars(new Item("A", 50, -5), new Item("B", -5, 20)));

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Lime, GetBar(bitmap, view, 0));
        Assert.Equal(Red, GetBar(bitmap, view, 1));
    }

    [Fact]
    public void WithoutThresholdsTheKeyChangesNothing()
    {
        // Arrange
        var series = Bars(new Item("A", 50, -5), new Item("B", -5, 20));
        series.Thresholds.Clear();
        series.NegativeColor = Colors.Red;
        series.ColorKey = "Rate";
        using var view = Chart(series);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Blue, GetBar(bitmap, view, 0));
        Assert.Equal(Red, GetBar(bitmap, view, 1));
    }

    [Fact]
    public void ChangingTheKeyColorsTheBarsAgain()
    {
        // Arrange
        var series = Bars(new Item("A", 50, -5));
        using var view = Chart(series);
        view.AnimationEnabled = false;
        view.Handler = new TestViewHandler(new object());
        using var before = view.Paint(360, 240);

        // Act
        series.ColorKey = "Rate";
        using var after = view.Paint(360, 240);

        // Assert
        Assert.Equal(Lime, GetBar(before, view, 0));
        Assert.Equal(Red, GetBar(after, view, 0));
    }

    [Theory]
    [InlineData(ChartStackMode.Normal)]
    [InlineData(ChartStackMode.Percent)]
    public void StackedBarsAreColoredByTheOtherValue(ChartStackMode mode)
    {
        // Arrange
        var first = Bars(new Item("A", 50, -5));
        var second = Bars(new Item("A", 50, 20));
        first.ColorKey = second.ColorKey = "Rate";
        first.StackGroup = second.StackGroup = "S";
        using var view = Chart(first, second);
        view.StackMode = mode;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Red, GetBar(bitmap, view, 0));
        Assert.Equal(Lime, GetBar(bitmap, view, 0, 1));
    }

    [Fact]
    public void AHorizontalChartColorsTheBarsByTheOtherValue()
    {
        // Arrange
        var series = Bars(new Item("A", 50, -5), new Item("B", 50, 20));
        series.ColorKey = "Rate";
        using var view = Chart(series);
        view.Orientation = ChartOrientation.Horizontal;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Red, GetBar(bitmap, view, 0));
        Assert.Equal(Lime, GetBar(bitmap, view, 1));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ScattersAndBubblesAreColoredByTheOtherValue(bool bubble)
    {
        // Arrange
        var series = bubble ? new BubbleSeries { SizeKey = "Value" } : new ScatterSeries { MarkerSize = 16 };
        series.ItemsSource = new List<Item> { new("A", 50, -5), new("B", 50, 20), new("C", 50, null) };
        series.ValueAccessors = Item.Accessors;
        series.XKey = "Name";
        series.YKey = "Value";
        series.ColorKey = "Rate";
        series.FillOpacity = 1;
        AddThresholds(series);
        using var view = Chart(series);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var y = view.ChartLayout.YAxis.ToPixel(50);
        Assert.Equal(Red, GetPixel(bitmap, view.ChartLayout.XAxis.ToPixel(0), y));
        Assert.Equal(Lime, GetPixel(bitmap, view.ChartLayout.XAxis.ToPixel(1), y));
        Assert.Equal(Blue, GetPixel(bitmap, view.ChartLayout.XAxis.ToPixel(2), y));
    }

    [Fact]
    public void TheLegendAndTheTooltipFollowTheOtherValue()
    {
        // Arrange
        var series = Bars(new Item("A", 50, -5), new Item("B", 50, 20));
        series.Title = "Sales";
        series.ColorKey = "Rate";
        using var view = Chart(series);
        view.LegendVisible = true;
        view.LegendValues = ChartLegendValues.Last;
        view.LegendMode = ChartLegendMode.Table;

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal("Sales 50", view.GetTrackingText(0, 0).Text);
        Assert.Equal(20, view.ChartLayout.Geometries[0].PaintedValue[1]);
        Assert.Equal(50, view.ChartLayout.Geometries[0].Value[1]);
    }

    [Fact]
    public void TheColorsStayWithTheirBarsWhileTheDataMoves()
    {
        // Arrange
        var items = new ObservableCollection<Item> { new("A", 50, -5), new("B", 50, 20) };
        var series = Bars();
        series.ItemsSource = items;
        series.ColorKey = "Rate";
        using var view = Chart(series);
        var driver = new TestAnimationDriver();
        view.AnimationDriver = driver;
        view.EntranceAnimation = ChartEntranceAnimation.None;
        view.AnimationEasing = Easing.Linear;
        view.OnAttached();
        using var first = view.Paint(360, 240);

        // Act
        items[0] = new Item("A", 80, -5);
        using var changed = view.Paint(360, 240);
        driver.Frame("ClamChartViewData", 0.5);
        using var moving = view.Paint(360, 240);

        // Assert
        Assert.InRange(view.Interpolator.GetGeometry(view.ChartLayout, 0).End[0], 60, 70);
        Assert.Equal(Red, GetBar(moving, view, 0));
        Assert.Equal(Lime, GetBar(moving, view, 1));
    }

    [Fact]
    public void ANumberListIsReadThroughTheSelector()
    {
        // Arrange
        var series = new BarSeries { ItemsSource = new List<double> { 50, 60 }, ColorSelector = static x => (double)x > 55 ? 1 : -1, Color = Colors.Blue };
        AddThresholds(series);
        using var view = Chart(series);

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.Equal(Red, GetBar(bitmap, view, 0));
        Assert.Equal(Lime, GetBar(bitmap, view, 1));
    }

    [Fact]
    public void TheOtherValueDoesNotAllocateWhileDrawing()
    {
        // Arrange
        var series = Bars(new Item("A", 50, -5), new Item("B", 50, 20));
        series.ColorKey = "Rate";
        using var view = Chart(series);
        using var plain = Chart(Bars(new Item("A", 50, -5), new Item("B", 50, 20)));
        using var first = view.Paint(360, 240);
        using var second = plain.Paint(360, 240);

        // Act
        var allocated = MeasurePaint(view);
        var expected = MeasurePaint(plain);

        // Assert
        Assert.Equal(expected, allocated);
    }

    private static SKColor GetBar(SKBitmap bitmap, TestClamChartView view, int index, int seriesIndex = 0)
    {
        var layout = view.ChartLayout;
        var geometry = layout.Geometries[seriesIndex];
        var (from, to) = geometry.GetBarRange(geometry.X[index]);
        var along = layout.XAxis.ToPixel((from + to) / 2);
        var across = layout.YAxis.ToPixel((geometry.Start[index] + geometry.End[index]) / 2);
        return layout.Orientation == ChartOrientation.Vertical ? GetPixel(bitmap, along, across) : GetPixel(bitmap, across, along);
    }

    private static BarSeries Bars(params Item[] items)
    {
        var series = new BarSeries { ItemsSource = items.ToList(), ValueAccessors = Item.Accessors, XKey = "Name", YKey = "Value", Color = Colors.Blue };
        AddThresholds(series);
        return series;
    }

    private static void AddThresholds(ChartSeries series)
    {
        series.Color = Colors.Blue;
        series.Thresholds.Add(new ChartThreshold { Value = Double.NegativeInfinity, Color = Colors.Red });
        series.Thresholds.Add(new ChartThreshold { Value = 0, Color = Colors.Lime });
    }

    private static TestClamChartView Chart(params ChartSeries[] series)
    {
        var view = new TestClamChartView { YAxis = new NumericAxis { GridLinesVisible = false } };
        foreach (var item in series)
        {
            view.Series.Add(item);
        }

        return view;
    }

    private sealed record Item(string Name, double Value, double? Rate)
    {
        public static ChartAccessorCollection<Item> Accessors { get; } = new() { { "Name", static x => x.Name }, { "Value", static x => x.Value }, { "Rate", static x => x.Rate } };
    }
}
