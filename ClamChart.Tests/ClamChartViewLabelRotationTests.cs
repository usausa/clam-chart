namespace ClamChart.Tests;

using ClamChart.Layout;

using SkiaSharp;

using static ClamChart.Tests.TestChartPixels;

public sealed class ClamChartViewLabelRotationTests
{
    private const double Tolerance = 0.01;

    private static readonly string[] Names = ["Tokyo branch", "Osaka branch", "Nagoya branch", "Fukuoka branch", "Sapporo branch", "Sendai branch", "Hiroshima branch", "Niigata branch"];

    [Theory]
    [InlineData(-90.1)]
    [InlineData(90.1)]
    [InlineData(Double.NaN)]
    [InlineData(Double.PositiveInfinity)]
    public void AnglesOutsideTheRangeAreRejected(double angle)
    {
        // Arrange
        var axis = new CategoryAxis { LabelRotation = 30 };

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => axis.LabelRotation = angle);

        // Assert
        Assert.Equal(nameof(CategoryAxis.LabelRotation), exception.ParamName);
        Assert.Equal(30, axis.LabelRotation);
        axis.LabelRotation = -90;
        axis.LabelRotation = 90;
        Assert.Equal(90, axis.LabelRotation);
    }

    [Fact]
    public void RotatedLabelsShowMoreNamesAndTakeTheirHeight()
    {
        // Arrange
        using var flat = Chart(0);
        using var slanted = Chart(45);
        using var upright = Chart(90);

        // Act
        using var first = flat.Paint(360, 480);
        using var second = slanted.Paint(360, 480);
        using var third = upright.Paint(360, 480);

        // Assert
        Assert.True(flat.ChartLayout.XAxis.Labels.Count < Names.Length);
        Assert.Equal(Names.Length, slanted.ChartLayout.XAxis.Labels.Count);
        Assert.Equal(Names.Length, upright.ChartLayout.XAxis.Labels.Count);
        Assert.True(slanted.ChartLayout.PlotBounds.Bottom < flat.ChartLayout.PlotBounds.Bottom - 10);
        Assert.True(upright.ChartLayout.PlotBounds.Bottom < slanted.ChartLayout.PlotBounds.Bottom - 10);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    [InlineData(45)]
    [InlineData(90)]
    [InlineData(-1)]
    [InlineData(-30)]
    [InlineData(-45)]
    [InlineData(-90)]
    public void LabelsStartAtTheirTickAndStayInTheChart(double angle)
    {
        // Arrange
        using var view = Chart(angle);

        // Act
        using var bitmap = view.Paint(360, 480);

        // Assert
        var layout = view.ChartLayout;
        var axis = layout.XAxis;
        Assert.Equal(angle, axis.LabelRotation);
        Assert.True(axis.LabelHeight <= (layout.Bounds.Height / 3) + Tolerance);
        foreach (var label in axis.Labels)
        {
            var tick = axis.ToPixel(label.Value);
            Assert.Equal(tick, angle > 0 ? label.Bounds.X : label.Bounds.Right, Tolerance);
            var (left, top, right, bottom) = GetBox(label.Bounds, angle);
            var side = label.Bounds.Height / 2;
            Assert.InRange(left, layout.Bounds.X - side, tick + side);
            Assert.InRange(right, tick - side, layout.Bounds.Right + side);
            Assert.InRange(top, layout.PlotBounds.Bottom, layout.Bounds.Bottom);
            Assert.InRange(bottom, top, layout.Bounds.Bottom + Tolerance);
        }

        Assert.True(CountPixels(bitmap, 0, layout.PlotBounds.Bottom + 4, 360, 480, static c => c.Alpha > 0) > 100);
    }

    [Theory]
    [InlineData(45)]
    [InlineData(-45)]
    public void TheTextIsDrawnAlongTheAngle(double angle)
    {
        // Arrange
        using var view = new TestClamChartView();
        view.LegendVisible = false;
        view.XAxis = new CategoryAxis { LabelRotation = angle };
        view.Series.Add(new BarSeries { ItemsSource = new List<ChartEntry> { new("MMMMMMMMMM", 1) } });

        // Act
        using var bitmap = view.Paint(360, 240);

        // Assert
        var layout = view.ChartLayout;
        var tick = layout.XAxis.ToPixel(0);
        var top = layout.PlotBounds.Bottom + 4;
        var left = CountPixels(bitmap, tick - 100, top, 90, 100, static c => c.Alpha > 0);
        var right = CountPixels(bitmap, tick + 10, top, 90, 100, static c => c.Alpha > 0);
        Assert.True(angle > 0 ? right > 100 : left > 100);
        Assert.Equal(0, angle > 0 ? left : right);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(60)]
    [InlineData(-20)]
    [InlineData(-60)]
    [InlineData(90)]
    public void ShownLabelsDoNotOverlap(double angle)
    {
        // Arrange
        using var view = Chart(angle, Enumerable.Range(0, 40).Select(static x => "Branch " + x.ToString(CultureInfo.InvariantCulture)).ToArray());

        // Act
        using var bitmap = view.Paint(360, 480);

        // Assert
        var labels = view.ChartLayout.XAxis.Labels;
        Assert.InRange(labels.Count, 2, 39);
        var (sine, cosine) = Math.SinCos(Math.Abs(angle) * Math.PI / 180);
        for (var i = 1; i < labels.Count; i++)
        {
            var distance = view.ChartLayout.XAxis.ToPixel(labels[i].Value) - view.ChartLayout.XAxis.ToPixel(labels[i - 1].Value);
            var height = labels[i].Bounds.Height;
            var width = Math.Max(labels[i].Width, labels[i - 1].Width);
            Assert.True((distance * sine >= height - Tolerance) || (distance * cosine >= width - Tolerance));
        }
    }

    [Theory]
    [InlineData(4)]
    [InlineData(-4)]
    public void NamesOfDifferentLengthsDoNotOverlap(double angle)
    {
        // Arrange
        using var view = Chart(angle, Enumerable.Range(0, 12).Select(static x => new string('W', 1 + ((x * 5) % 7)) + (char)('A' + x)).ToArray());

        // Act
        using var bitmap = view.Paint(360, 480);

        // Assert
        var axis = view.ChartLayout.XAxis;
        Assert.InRange(axis.Labels.Count, 2, 11);
        for (var i = 1; i < axis.Labels.Count; i++)
        {
            var distance = axis.ToPixel(axis.Labels[i].Value) - axis.ToPixel(axis.Labels[i - 1].Value);
            Assert.InRange(distance * Math.Cos(angle * Math.PI / 180), (angle > 0 ? axis.Labels[i - 1] : axis.Labels[i]).Width - Tolerance, 360);
        }
    }

    [Fact]
    public void ShortNamesAreAllShownAtASmallAngle()
    {
        // Arrange
        using var view = Chart(1, ["A", "B", "C", "D", "E", "F", "G", "H"]);

        // Act
        using var bitmap = view.Paint(360, 480);

        // Assert
        Assert.Equal(8, view.ChartLayout.XAxis.Labels.Count);
    }

    [Fact]
    public void UprightNamesNeedOnlyTheirLineHeight()
    {
        // Arrange
        using var sample = Chart(90);
        using var first = sample.Paint(360, 480);
        var lineHeight = sample.ChartLayout.XAxis.Labels[0].Bounds.Height;
        var count = (int)(sample.ChartLayout.PlotBounds.Width / (lineHeight + 2));
        using var view = Chart(90, Enumerable.Range(0, count).Select(static x => $"N{x}").ToArray());

        // Act
        using var bitmap = view.Paint(360, 480);

        // Assert
        Assert.Equal(count, view.ChartLayout.XAxis.Labels.Count);
    }

    [Fact]
    public void NarrowUprightNamesKeepTheLineHeight()
    {
        // Arrange
        using var view = Chart(90, ["I", "l"]);

        // Act
        using var bitmap = view.Paint(360, 480);

        // Assert
        var axis = view.ChartLayout.XAxis;
        Assert.InRange(axis.Labels[0].Width, 1, axis.Labels[0].Bounds.Height - 1);
        Assert.Equal(axis.Labels[0].Bounds.Height, axis.LabelHeight, Tolerance);
    }

    [Theory]
    [InlineData(90)]
    [InlineData(45)]
    [InlineData(-30)]
    public void LongNamesEndWithinAThirdOfTheHeight(double angle)
    {
        // Arrange
        using var view = Chart(angle, [new string('W', 200), "B"]);

        // Act
        using var bitmap = view.Paint(360, 480);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(layout.Bounds.Height * 2 / 3, layout.PlotBounds.Bottom - layout.Bounds.Y, Tolerance);
        Assert.True(Double.IsFinite(layout.XAxis.Labels[0].MaxWidth));
        Assert.Equal(Double.PositiveInfinity, layout.XAxis.Labels[1].MaxWidth);
    }

    [Theory]
    [InlineData(20, 1)]
    [InlineData(-20, 0)]
    public void NamesThatLeaveTheSideAreShortened(double angle, int index)
    {
        // Arrange
        using var view = Chart(angle, [new string('W', 20), new string('M', 20)]);

        // Act
        using var bitmap = view.Paint(200, 480);

        // Assert
        var layout = view.ChartLayout;
        var label = layout.XAxis.Labels.Single(x => x.Value.Equals(index));
        var (left, _, right, _) = GetBox(label.Bounds, angle);
        Assert.True(Double.IsFinite(label.MaxWidth));
        Assert.InRange(left, layout.Bounds.X - (label.Bounds.Height / 2), layout.Bounds.Right);
        Assert.InRange(right, layout.Bounds.X, layout.Bounds.Right + (label.Bounds.Height / 2));
    }

    [Fact]
    public void OtherSidesKeepTheirLabels()
    {
        // Arrange
        using var bars = Chart(45);
        bars.Orientation = ChartOrientation.Horizontal;
        using var plain = Chart(0);
        plain.Orientation = ChartOrientation.Horizontal;
        using var top = Chart(45);
        top.XAxis!.Position = ChartAxisPosition.Opposite;

        // Act
        using var first = bars.Paint(360, 480);
        using var second = plain.Paint(360, 480);
        using var third = top.Paint(360, 480);

        // Assert
        Assert.Equal(0, bars.ChartLayout.XAxis.LabelRotation);
        Assert.Equal(plain.ChartLayout.PlotBounds, bars.ChartLayout.PlotBounds);
        Assert.Equal(plain.ChartLayout.XAxis.Labels, bars.ChartLayout.XAxis.Labels);
        Assert.Equal(0, top.ChartLayout.XAxis.LabelRotation);
    }

    [Fact]
    public void HiddenLabelsTakeNoHeight()
    {
        // Arrange
        using var view = Chart(90);
        view.XAxis!.LabelsVisible = false;
        using var plain = Chart(0);
        plain.XAxis!.LabelsVisible = false;

        // Act
        using var first = view.Paint(360, 480);
        using var second = plain.Paint(360, 480);

        // Assert
        Assert.Equal(plain.ChartLayout.PlotBounds, view.ChartLayout.PlotBounds);
    }

    [Fact]
    public void TheTitleIsBelowTheLabels()
    {
        // Arrange
        using var view = Chart(45);
        view.XAxis!.Title = "Branch";

        // Act
        using var bitmap = view.Paint(360, 480);

        // Assert
        var axis = view.ChartLayout.XAxis;
        Assert.InRange(axis.TitleBounds.Bottom, 0, view.ChartLayout.Bounds.Bottom + Tolerance);
        Assert.All(axis.Labels, x => Assert.True(GetBox(x.Bounds, 45).Bottom <= axis.TitleBounds.Y));
    }

    [Fact]
    public void TheHeightFollowsTheShownText()
    {
        // Arrange
        using var plain = Chart(90);
        using var cut = Chart(90);
        ((CategoryAxis)cut.XAxis!).LabelMaxLength = 3;
        using var formatted = Chart(90);
        ((CategoryAxis)formatted.XAxis!).LabelFormatter = static x => x[..1];

        // Act
        using var first = plain.Paint(360, 480);
        using var second = cut.Paint(360, 480);
        using var third = formatted.Paint(360, 480);

        // Assert
        Assert.True(cut.ChartLayout.XAxis.LabelHeight < plain.ChartLayout.XAxis.LabelHeight);
        Assert.True(formatted.ChartLayout.XAxis.LabelHeight < cut.ChartLayout.XAxis.LabelHeight);
        Assert.Equal("Tok…", cut.ChartLayout.XAxis.Labels[0].Text);
    }

    [Fact]
    public void TheMaximumCountAndTheReversedAxisStillApply()
    {
        // Arrange
        using var view = Chart(60);
        view.XAxis!.MaxLabelCount = 3;
        view.XAxis!.IsInversed = true;

        // Act
        using var bitmap = view.Paint(360, 480);

        // Assert
        var axis = view.ChartLayout.XAxis;
        Assert.InRange(axis.Labels.Count, 2, 3);
        Assert.All(axis.Labels, x => Assert.Equal(axis.ToPixel(x.Value), x.Bounds.X, Tolerance));
    }

    [Fact]
    public void ChangingTheAngleLaysOutAgain()
    {
        // Arrange
        using var view = Chart(0);
        using var first = view.Paint(360, 480);
        var before = view.ChartLayout.PlotBounds;

        // Act
        ((CategoryAxis)view.XAxis!).LabelRotation = 90;
        using var second = view.Paint(360, 480);
        var rotated = view.ChartLayout.PlotBounds;
        ((CategoryAxis)view.XAxis!).LabelRotation = 0;
        using var third = view.Paint(360, 480);

        // Assert
        Assert.True(rotated.Bottom < before.Bottom);
        Assert.Equal(before, view.ChartLayout.PlotBounds);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(40, 30)]
    [InlineData(360, 20)]
    public void TinyChartsAreDrawn(double width, double height)
    {
        // Arrange
        using var view = Chart(60);

        // Act
        using var bitmap = view.Paint(width, height);

        // Assert
        Assert.True(view.ChartLayout.PlotBounds.Height >= 0);
    }

    [Fact]
    public void DrawingDoesNotAllocateMore()
    {
        // Arrange
        using var view = Chart(45);
        using var plain = Chart(0);
        using var first = view.Paint(360, 240);
        using var second = plain.Paint(360, 240);

        // Act
        var rotated = MeasurePaint(view);

        // Assert
        Assert.Equal(MeasurePaint(plain), rotated);
    }

    private static (double Left, double Top, double Right, double Bottom) GetBox(ChartRect bounds, double angle)
    {
        var matrix = SKMatrix.CreateRotationDegrees((float)angle, (float)(angle > 0 ? bounds.X : bounds.Right), (float)bounds.CenterY);
        var box = matrix.MapRect(new SKRect((float)bounds.X, (float)bounds.Y, (float)bounds.Right, (float)bounds.Bottom));
        return (box.Left, box.Top, box.Right, box.Bottom);
    }

    private static TestClamChartView Chart(double angle, string[]? names = null)
    {
        var view = new TestClamChartView { LegendVisible = false, XAxis = new CategoryAxis { LabelRotation = angle } };
        view.Series.Add(new BarSeries { ItemsSource = (names ?? Names).Select(static (x, i) => new ChartEntry(x, i + 1)).ToList() });
        return view;
    }
}
