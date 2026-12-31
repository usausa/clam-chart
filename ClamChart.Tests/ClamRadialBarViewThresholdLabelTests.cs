namespace ClamChart.Tests;

using System.Globalization;

using static ClamChart.Tests.TestChartPixels;

public sealed class ClamRadialBarViewThresholdLabelTests
{
    [Fact]
    public void TheLabelsAreHiddenByDefault()
    {
        // Arrange
        using var view = Ring(25, 75);
        view.ThresholdLabelsVisible = false;
        using var plain = new ClamRadialBarView();

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        Assert.False(plain.ThresholdLabelsVisible);
        Assert.Empty(view.ChartLayout.Labels);
        Assert.Equal(150, view.ChartLayout.OuterRadius);
    }

    [Fact]
    public void OneSetIsWrittenOutsideTheOuterRing()
    {
        // Arrange
        using var view = Ring(120, 62.5, 25, -5, Double.NegativeInfinity);
        view.Culture = CultureInfo.GetCultureInfo("de-DE");
        view.ItemsSource = new List<ChartEntry> { new("A", 50), new("B", 20) };

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(["25%", "62,5%"], layout.Labels.Select(static x => x.Text));
        Assert.Equal(layout.CenterX + layout.OuterRadius + 4, layout.Labels[0].Bounds.X, 9);
        Assert.Equal(layout.CenterY, layout.Labels[0].Bounds.CenterY, 9);
        Assert.True(layout.Labels[1].Bounds.CenterX < layout.CenterX);
        Assert.True(layout.Labels[1].Bounds.CenterY > layout.CenterY);
        Assert.All(layout.Labels, x => Assert.True(CountPixels(bitmap, x.Bounds.X, x.Bounds.Y, x.Bounds.Width, x.Bounds.Height, static c => c.Alpha > 0) > 20));
    }

    [Fact]
    public void TheLabelsUseTheSecondaryTextColor()
    {
        // Arrange
        using var view = Ring(25, 75);
        view.SecondaryTextColor = Colors.Red;
        view.MutedTextColor = Colors.Blue;

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        Assert.All(view.ChartLayout.Labels, x => Assert.True(CountPixels(bitmap, x.Bounds.X, x.Bounds.Y, x.Bounds.Width, x.Bounds.Height, static c => (c.Red > 200) && (c.Blue < 50)) > 10));
        Assert.All(view.ChartLayout.Labels, x => Assert.Equal(0, CountPixels(bitmap, x.Bounds.X, x.Bounds.Y, x.Bounds.Width, x.Bounds.Height, static c => c.Blue > 100)));
    }

    [Theory]
    [InlineData(0, 360, false, ChartCapStyle.Flat)]
    [InlineData(0, 360, true, ChartCapStyle.Flat)]
    [InlineData(225, 270, true, ChartCapStyle.Round)]
    [InlineData(270, 180, false, ChartCapStyle.Round)]
    public void TheLabelsStayInsideTheViewAndOffTheRings(double start, double sweep, bool markers, ChartCapStyle cap)
    {
        // Arrange
        using var view = Ring([.. Enumerable.Range(0, 11).Select(static i => i * 10d)]);
        view.StartAngle = start;
        view.SweepAngle = sweep;
        view.ThresholdMarkersVisible = markers;
        view.CapStyle = cap;
        view.ContentPadding = 0;

        // Act
        using var bitmap = view.Paint(320, 260);

        // Assert
        var layout = view.ChartLayout;
        var edge = markers ? layout.MarkerRadius + (layout.MarkerWidth / 2) : layout.OuterRadius;
        Assert.True(layout.Labels.Count >= 9);
        Assert.Equal(sweep < 360, layout.Labels.Any(static x => x.Text == "100%"));
        for (var i = 0; i < layout.Labels.Count; i++)
        {
            var bounds = layout.Labels[i].Bounds;
            Assert.InRange(bounds.X, 0, 320 - bounds.Width);
            Assert.InRange(bounds.Y, 0, 260 - bounds.Height);
            var across = Math.Max(Math.Abs(bounds.CenterX - layout.CenterX) - (bounds.Width / 2), 0);
            var down = Math.Max(Math.Abs(bounds.CenterY - layout.CenterY) - (bounds.Height / 2), 0);
            Assert.True(Math.Sqrt((across * across) + (down * down)) >= edge + 2);
            for (var j = i + 1; j < layout.Labels.Count; j++)
            {
                var other = layout.Labels[j].Bounds;
                Assert.True((other.X >= bounds.Right) || (bounds.X >= other.Right) || (other.Y >= bounds.Bottom) || (bounds.Y >= other.Bottom));
            }
        }
    }

    [Fact]
    public void ALabelBesideTheRingEndsAtTheEdgeOfTheView()
    {
        // Arrange
        using var view = Ring(25);
        view.ContentPadding = 0;

        // Act
        using var bitmap = view.Paint(200, 300);

        // Assert
        Assert.InRange(view.ChartLayout.Labels[0].Bounds.Right, 198, 200);
    }

    [Fact]
    public void ALabelThatWouldCoverAnEarlierOneIsLeftOut()
    {
        // Arrange
        using var view = Ring(100, 51, 50, 0);

        // Act
        using var bitmap = view.Paint(200, 200);

        // Assert
        Assert.Equal(["0%", "50%"], view.ChartLayout.Labels.Select(static x => x.Text));
    }

    [Fact]
    public void TheSmallestDensityHasNoLabels()
    {
        // Arrange
        using var view = Ring(25, 75);
        view.Density = ChartDensity.Minimal;

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        Assert.Empty(view.ChartLayout.Labels);
    }

    [Fact]
    public void WithoutRingsThereAreNoLabels()
    {
        // Arrange
        using var view = Ring(25, 75);
        view.ItemsSource = new List<ChartEntry>();

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        Assert.Empty(view.ChartLayout.Labels);
    }

    [Fact]
    public void AViewWithoutRoomHasNoLabels()
    {
        // Arrange
        using var view = Ring(25, 75);
        view.Density = ChartDensity.Full;

        // Act
        using var bitmap = view.Paint(40, 40);

        // Assert
        Assert.Empty(view.ChartLayout.Labels);
        Assert.Equal(0, view.ChartLayout.OuterRadius);
    }

    [Fact]
    public void ChangingAThresholdMovesItsLabel()
    {
        // Arrange
        using var view = Ring(25);
        view.OnAttached();
        using var first = view.Paint(300, 300);
        var before = view.ChartLayout.Labels[0];

        // Act
        view.Thresholds[0].Value = 75;
        using var second = view.Paint(300, 300);

        // Assert
        Assert.Equal(("25%", "75%"), (before.Text, view.ChartLayout.Labels[0].Text));
        Assert.True(before.Bounds.X > view.ChartLayout.CenterX);
        Assert.True(view.ChartLayout.Labels[0].Bounds.X < view.ChartLayout.CenterX);
    }

    [Fact]
    public void DrawingTheLabelsDoesNotAllocate()
    {
        // Arrange
        using var view = Ring(25, 75);
        using var plain = Ring(25, 75);
        plain.ThresholdLabelsVisible = false;
        using var first = view.Paint(360, 240);
        using var second = plain.Paint(360, 240);

        // Act & Assert
        Assert.Equal(MeasurePaint(plain), MeasurePaint(view));
    }

    private static TestClamRadialBarView Ring(params double[] thresholds)
    {
        var view = new TestClamRadialBarView
        {
            ItemsSource = new List<ChartEntry> { new("A", 50) },
            Culture = CultureInfo.InvariantCulture,
            ContentPadding = new Thickness(0),
            LegendVisible = false,
            ThresholdLabelsVisible = true
        };
        foreach (var value in thresholds)
        {
            view.Thresholds.Add(new ChartThreshold { Value = value, Level = ChartThresholdLevel.Warning });
        }

        return view;
    }
}
