namespace ClamChart.Tests;

using SkiaSharp;

public sealed class ChartAxisStyleTests
{
    private static readonly SKColor Red = new(255, 0, 0);

    private static readonly SKColor Blue = new(0, 0, 255);

    private static readonly SKColor Green = new(0, 255, 0);

    private static readonly SKColor Yellow = new(255, 255, 0);

    [Fact]
    public void AxisCarriesItsOwnDefaults()
    {
        // Arrange
        var axis = new NumericAxis();

        // Act & Assert
        Assert.Equal(11d, axis.LabelFontSize);
        Assert.Null(axis.LineColor);
        Assert.Null(axis.GridLineColor);
        Assert.Equal(0d, axis.GridLineThickness);
    }

    [Fact]
    public void InvalidAxisValuesThrowWhenAssigned()
    {
        // Arrange
        var axis = new NumericAxis();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => axis.LabelFontSize = 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => axis.LabelFontSize = Double.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => axis.GridLineThickness = -1);
    }

    [Fact]
    public void EachAxisDrawsItsOwnGridLines()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.XAxis = new CategoryAxis { GridLinesVisible = true, GridLineColor = Colors.Red, GridLineThickness = 2 };
        view.YAxis = new NumericAxis { GridLinesVisible = true, GridLineColor = Colors.Blue, GridLineThickness = 2 };
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 2, 5, 3 } });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(Contains(bitmap, Red), "縦の罫線が X 軸の色で描かれていない");
        Assert.True(Contains(bitmap, Blue), "横の罫線が Y 軸の色で描かれていない");
    }

    [Fact]
    public void AnAxisWithoutColorsUsesTheColorsOfTheView()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.AxisLineColor = Colors.Blue;
        view.GridLineColor = Colors.Red;
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 2, 5, 3 }, Color = Colors.Black });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(Contains(bitmap, Red), "罫線がビューの色で描かれていない");
        Assert.True(Contains(bitmap, Blue), "基線がビューの色で描かれていない");
    }

    [Fact]
    public void TheColorsOfAnAxisComeBeforeThoseOfTheView()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.AxisLineColor = Colors.Lime;
        view.GridLineColor = Colors.Lime;
        view.XAxis = new CategoryAxis { LineColor = Colors.Blue };
        view.YAxis = new NumericAxis { GridLineColor = Colors.Red };
        view.SecondaryYAxis = new NumericAxis { LineColor = Colors.Yellow, TickAlignment = ChartTickAlignment.Independent };
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 2, 5, 3 }, Color = Colors.Black });
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 20, 70, 30 }, Color = Colors.Black, YAxis = ChartAxisTarget.Secondary });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(Contains(bitmap, Red), "罫線が軸の色で描かれていない");
        Assert.True(Contains(bitmap, Blue), "基線が軸の色で描かれていない");
        Assert.True(Contains(bitmap, Yellow), "第 2 軸の目盛りが軸の色で描かれていない");
        Assert.False(Contains(bitmap, Green), "軸の色があるのにビューの色で描かれている");
    }

    [Theory]
    [InlineData(ChartOrientation.Vertical)]
    [InlineData(ChartOrientation.Horizontal)]
    public void TheBaselineIsTheLineOfTheXAxis(ChartOrientation orientation)
    {
        // Arrange
        using var view = new TestClamChartView();
        view.Orientation = orientation;
        view.XAxis = new CategoryAxis { LineColor = Colors.Blue };
        view.YAxis = new NumericAxis { LineColor = Colors.Red };
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 2, 5, 3 }, Color = Colors.Black });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(Contains(bitmap, Blue), "基線が X 軸の色で描かれていない");
        Assert.False(Contains(bitmap, Red), "基線が Y 軸の色で描かれている");
    }

    [Fact]
    public void TheTicksOfTheSecondaryAxisUseTheAxisLineColorOfTheView()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.AxisLineColor = Colors.Blue;
        view.XAxis = new CategoryAxis { LineColor = Colors.Transparent };
        view.SecondaryYAxis = new NumericAxis { TickAlignment = ChartTickAlignment.Independent };
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 2, 5, 3 }, Color = Colors.Black });
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 20, 70, 30 }, Color = Colors.Black, YAxis = ChartAxisTarget.Secondary });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(Contains(bitmap, Blue), "第 2 軸の目盛りがビューの色で描かれていない");
    }

    [Fact]
    public void TheHairlinesOfTheLegendTableUseTheGridLineColorOfTheView()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.GridLineColor = Colors.Red;
        view.LegendVisible = true;
        view.LegendMode = ChartLegendMode.Table;
        view.LegendValues = ChartLegendValues.Max;
        view.YAxis = new NumericAxis { GridLinesVisible = false };
        view.Series.Add(new LineSeries { Title = "A", ItemsSource = new List<double> { 2, 5, 3 }, Color = Colors.Black });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        Assert.True(Contains(bitmap, Red), "凡例の表の罫線がビューの色で描かれていない");
    }

    [Fact]
    public void ColorsOfTheViewChangedAfterADrawAreUsed()
    {
        // Arrange
        using var view = new TestClamChartView();
        view.AxisLineColor = Colors.Lime;
        view.GridLineColor = Colors.Lime;
        view.Series.Add(new LineSeries { ItemsSource = new List<double> { 2, 5, 3 }, Color = Colors.Black });
        using var before = view.Paint(360, 240);

        // Act
        view.AxisLineColor = Colors.Blue;
        view.GridLineColor = Colors.Red;
        using var after = view.Paint(360, 240);

        // Assert
        Assert.True(Contains(before, Green), "変える前の色で描かれていない");
        Assert.False(Contains(after, Green), "変える前の色が残っている");
        Assert.True(Contains(after, Red), "罫線が変えた後の色で描かれていない");
        Assert.True(Contains(after, Blue), "基線が変えた後の色で描かれていない");
    }

    [Fact]
    public void TheColorOfAChartTypeComesBeforeTheOneOfEveryChart()
    {
        // Arrange
        using var radar = new TestClamRadarChartView();
        radar.GridLineColor = Colors.Red;
        using var timeline = new TestClamStateTimelineView();
        timeline.GridLineColor = Colors.Red;
        using var sparkline = new TestClamSparklineView();
        sparkline.AxisLineColor = Colors.Red;

        // Act & Assert
        Assert.Equal(Colors.Red, radar.EffectiveStyle.GridLineColor);
        Assert.Equal(Colors.Red, timeline.EffectiveStyle.GridLineColor);
        Assert.Equal(Colors.Red, sparkline.EffectiveStyle.AxisLineColor);
        radar.WebColor = Colors.Blue;
        timeline.SeparatorColor = Colors.Blue;
        sparkline.BaselineColor = Colors.Blue;
        Assert.Equal(Colors.Blue, radar.EffectiveStyle.GridLineColor);
        Assert.Equal(Colors.Blue, timeline.EffectiveStyle.GridLineColor);
        Assert.Equal(Colors.Blue, sparkline.EffectiveStyle.AxisLineColor);
    }

    [Fact]
    public void LabelFontSizeOfTheAxisChangesTheLayout()
    {
        // Arrange
        using var small = new TestClamChartView();
        using var large = new TestClamChartView();
        small.YAxis = new NumericAxis { LabelFontSize = 8 };
        large.YAxis = new NumericAxis { LabelFontSize = 28 };
        small.Series.Add(new LineSeries { ItemsSource = new List<double> { 1000, 2000, 3000 } });
        large.Series.Add(new LineSeries { ItemsSource = new List<double> { 1000, 2000, 3000 } });

        // Act
        using var smallBitmap = small.Paint(360, 240);
        using var largeBitmap = large.Paint(360, 240);

        // Assert
        Assert.True(InkedColumns(smallBitmap) > InkedColumns(largeBitmap), "大きい文字のほうが描画域が狭くなっていない");
    }

    private static bool Contains(SKBitmap bitmap, SKColor color)
    {
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y) == color)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int InkedColumns(SKBitmap bitmap)
    {
        var count = 0;
        for (var x = 0; x < bitmap.Width; x++)
        {
            for (var y = 0; y < bitmap.Height; y++)
            {
                if (bitmap.GetPixel(x, y).Alpha > 0)
                {
                    count++;
                    break;
                }
            }
        }

        return count;
    }
}
