namespace ClamChart.Tests;

using System.Collections.ObjectModel;
using System.Globalization;

using ClamChart.Layout;

using SkiaSharp;

using static ClamChart.Tests.TestChartPixels;

public sealed class ChartValueMappingTests
{
    private static readonly SKColor Red = new(255, 0, 0);
    private static readonly SKColor Blue = new(0, 0, 255);

    public static TheoryData<object?, double, bool> Values => new()
    {
        { 0, 0, true },
        { 0d, 0, true },
        { -0d, 0, true },
        { 2L, 2, true },
        { 2.5m, 2.5, true },
        { (byte)3, 3, true },
        { "0", 0, true },
        { "2.50", 2.5, true },
        { "stopped", 0, false },
        { null, 0, false },
        { false, 0, false },
        { DayOfWeek.Sunday, 0, false },
        { Double.NaN, Double.NaN, false },
        { Double.PositiveInfinity, Double.PositiveInfinity, false },
        { 1, 0, false }
    };

    [Theory]
    [MemberData(nameof(Values))]
    public void OnlyTheSameNumberIsFound(object? value, double number, bool found)
    {
        // Arrange
        var mapping = new ChartValueMapping { Value = value };

        // Act
        var result = ValueMappingResolver.Find([mapping], number);

        // Assert
        Assert.Equal(found, ReferenceEquals(mapping, result));
    }

    [Fact]
    public void ATextValueIsReadTheSameWayInEveryCulture()
    {
        // Arrange
        var culture = CultureInfo.CurrentCulture;
        var mapping = new ChartValueMapping { Value = "0.5" };
        ChartValueMapping? result;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            // Act
            result = ValueMappingResolver.Find([mapping], 0.5);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        // Assert
        Assert.Same(mapping, result);
    }

    [Fact]
    public void TheFirstOfTheSameValuesIsUsed()
    {
        // Arrange
        ChartValueMapping[] mappings = [new() { Value = 1 }, new() { Value = 2, Text = "A" }, new() { Value = 2, Text = "B" }];

        // Act
        var result = ValueMappingResolver.Find(mappings, 2);

        // Assert
        Assert.Equal("A", result?.Text);
    }

    [Fact]
    public void TheListsAreEmptyByDefaultAndCannotBeNull()
    {
        // Arrange
        using var stat = new ClamStatView();
        using var gauge = new ClamBarGaugeView();
        using var ring = new ClamRadialBarView();

        // Act & Assert
        Assert.Empty(stat.ValueMappings);
        Assert.Empty(gauge.ValueMappings);
        Assert.Empty(ring.ValueMappings);
        Assert.Throws<ArgumentNullException>(() => stat.ValueMappings = null!);
        Assert.Throws<ArgumentNullException>(() => gauge.ValueMappings = null!);
        Assert.Throws<ArgumentNullException>(() => ring.ValueMappings = null!);
    }

    [Fact]
    public void AStatShowsTheTextWithoutTheUnit()
    {
        // Arrange
        using var view = Stat(0, new ChartValueMapping { Value = 0, Text = "Stopped" });
        view.Title = "Pump";
        view.Unit = "rpm";

        // Act
        using var mapped = view.Paint(200, 120);
        var (text, unit, summary) = (view.ChartLayout.ValueText, view.ChartLayout.Unit, SemanticProperties.GetDescription(view));
        view.Value = 50;
        using var plain = view.Paint(200, 120);

        // Assert
        Assert.Equal(("Stopped", null, "Pump: Stopped"), (text, unit, summary));
        Assert.Equal(("50", "rpm"), (view.ChartLayout.ValueText, view.ChartLayout.Unit));
    }

    [Fact]
    public void AColorAloneKeepsTheNumberAndTheUnit()
    {
        // Arrange
        using var view = Stat(0, new ChartValueMapping { Value = 0, Color = Colors.Red });
        view.Unit = "rpm";

        // Act
        using var bitmap = view.Paint(200, 120);

        // Assert
        Assert.Equal(("0", "rpm"), (view.ChartLayout.ValueText, view.ChartLayout.Unit));
    }

    [Fact]
    public void ATextAloneKeepsTheThresholdOfTheStat()
    {
        // Arrange
        using var view = Stat(95, new ChartValueMapping { Value = 95, Text = "Full" });
        view.ColorMode = ChartStatColorMode.Indicator;
        view.AlertAnimationEnabled = true;
        view.Thresholds.Add(new ChartThreshold { Value = 90, Level = ChartThresholdLevel.Critical });

        // Act
        using var bitmap = view.Paint(200, 120);

        // Assert
        Assert.Equal(ChartThresholdLevel.Critical, view.ChartLayout.IconLevel);
        Assert.True(view.EffectMilliseconds > 0);
        Assert.Equal(new SKColor(0xE0, 0x2F, 0x44), GetPixel(bitmap, 2, 60));
    }

    [Theory]
    [InlineData(ChartStatColorMode.Indicator)]
    [InlineData(ChartStatColorMode.Value)]
    [InlineData(ChartStatColorMode.Background)]
    public void AColorReplacesTheThresholdAndTheFillOfTheStat(ChartStatColorMode mode)
    {
        // Arrange
        using var view = Stat(95, new ChartValueMapping { Value = 95, Color = Colors.Red });
        view.ColorMode = mode;
        view.Fill = Colors.Blue;
        view.AlertAnimationEnabled = true;
        view.Thresholds.Add(new ChartThreshold { Value = 90, Level = ChartThresholdLevel.Critical });

        // Act
        using var bitmap = view.Paint(200, 120);

        // Assert
        Assert.Equal(ChartThresholdLevel.None, view.ChartLayout.IconLevel);
        Assert.Equal(0, view.EffectMilliseconds);
        Assert.True(CountPixels(bitmap, 0, 0, 200, 120, static x => IsHue(x, Red)) > 100);
        Assert.Equal(0, CountPixels(bitmap, 0, 0, 200, 120, static x => IsHue(x, Blue)));
        Assert.Equal(mode == ChartStatColorMode.Indicator, !view.ChartLayout.BandBounds.IsEmpty);
    }

    [Fact]
    public void ALevelBringsItsIconAndTheAlertToTheStat()
    {
        // Arrange
        using var view = Stat(10, new ChartValueMapping { Value = 10, Text = "Down", Level = ChartThresholdLevel.Critical });
        view.ColorMode = ChartStatColorMode.Indicator;
        view.AlertAnimationEnabled = true;
        view.Thresholds.Add(new ChartThreshold { Level = ChartThresholdLevel.Good });

        // Act
        using var bitmap = view.Paint(200, 120);

        // Assert
        Assert.Equal(ChartThresholdLevel.Critical, view.ChartLayout.IconLevel);
        Assert.True(view.EffectMilliseconds > 0);
        Assert.Equal(new SKColor(0xE0, 0x2F, 0x44), GetPixel(bitmap, 2, 60));
    }

    [Fact]
    public void AStatWithoutANumberIgnoresTheMappings()
    {
        // Arrange
        using var view = Stat(Double.NaN, new ChartValueMapping { Value = Double.NaN, Text = "Down", Color = Colors.Red });

        // Act
        using var bitmap = view.Paint(200, 120);

        // Assert
        Assert.NotEqual("Down", view.ChartLayout.ValueText);
        Assert.Equal(0, CountPixels(bitmap, 0, 0, 200, 120, static x => IsHue(x, Red)));
    }

    [Fact]
    public void TheTextIsShownWhileTheStatCounts()
    {
        // Arrange
        using var view = Stat(50, new ChartValueMapping { Value = 0, Text = "Stopped" });
        var driver = new TestAnimationDriver();
        view.AnimationDriver = driver;
        view.EntranceAnimation = ChartEntranceAnimation.None;
        view.OnAttached();
        using var first = view.Paint(200, 120);

        // Act
        view.Value = 0;
        using var counting = view.Paint(200, 120);
        var running = view.CountUp.IsRunning;
        driver.Finish("ClamStatViewValue");
        using var rest = view.Paint(200, 120);

        // Assert
        Assert.True(running);
        Assert.Equal(rest.Bytes, counting.Bytes);
    }

    [Fact]
    public void ChangingAMappingUpdatesTheViews()
    {
        // Arrange
        var mapping = new ChartValueMapping { Value = 50, Text = "A" };
        using var stat = Stat(50, mapping);
        using var gauge = Gauge([50], mapping);
        using var ring = Ring([50], mapping);
        stat.OnAttached();
        gauge.OnAttached();
        ring.OnAttached();
        using var first = stat.Paint(200, 120);
        using var second = gauge.Paint(200, 120);
        using var third = ring.Paint(200, 200);

        // Act
        mapping.Text = "B";
        using var fourth = stat.Paint(200, 120);
        using var fifth = gauge.Paint(200, 120);
        using var sixth = ring.Paint(200, 200);
        var changed = (stat.ChartLayout.ValueText, gauge.ChartLayout.Rows[0].ValueText, ring.ChartLayout.Rows[0].ValueText);
        stat.ValueMappings.Clear();
        gauge.ValueMappings.Clear();
        ring.ValueMappings = [new ChartValueMapping { Value = 50, Text = "C" }];
        using var seventh = stat.Paint(200, 120);
        using var eighth = gauge.Paint(200, 120);
        using var ninth = ring.Paint(200, 200);

        // Assert
        Assert.Equal(("B", "B", "B"), changed);
        Assert.Equal(("50", "50%", "C"), (stat.ChartLayout.ValueText, gauge.ChartLayout.Rows[0].ValueText, ring.ChartLayout.Rows[0].ValueText));
    }

    [Theory]
    [InlineData(ChartBarGaugeValueMode.Value, "50")]
    [InlineData(ChartBarGaugeValueMode.Percent, "50%")]
    [InlineData(ChartBarGaugeValueMode.ValueOfMaximum, "50 / 100")]
    public void ABarGaugeShowsTheTextInEveryValueMode(ChartBarGaugeValueMode mode, string expected)
    {
        // Arrange
        using var view = Gauge([0, 50, Double.NaN], new ChartValueMapping { Value = 0, Text = "Stopped" });
        view.ValueMode = mode;

        // Act
        using var bitmap = view.Paint(200, 120);

        // Assert
        Assert.Equal(["Stopped", expected, null], view.ChartLayout.Rows.Select(static x => x.ValueText));
        Assert.Equal($"Stopped, {expected}", SemanticProperties.GetDescription(view));
    }

    [Theory]
    [InlineData(ChartBarGaugeMode.Basic, ChartFillMode.Solid)]
    [InlineData(ChartBarGaugeMode.Basic, ChartFillMode.Gradient)]
    [InlineData(ChartBarGaugeMode.Segmented, ChartFillMode.Solid)]
    public void AColorPaintsTheWholeRowOfTheBarGauge(ChartBarGaugeMode mode, ChartFillMode fill)
    {
        // Arrange
        using var view = Gauge([60, 70], new ChartValueMapping { Value = 60, Color = Colors.Red });
        view.DisplayMode = mode;
        view.FillMode = fill;
        view.ValueColorMode = ChartBarGaugeValueColorMode.Bar;
        view.Thresholds.Add(new ChartThreshold { Color = Colors.Blue });
        view.Thresholds.Add(new ChartThreshold { Value = 40, Color = Colors.Lime });

        // Act
        using var bitmap = view.Paint(300, 120);

        // Assert
        var layout = view.ChartLayout;
        var first = layout.GetTrackBounds(0);
        var second = layout.GetTrackBounds(1);
        Assert.True(CountPixels(bitmap, first.X, first.Y, first.Width, first.Height, static x => IsHue(x, Red)) > 100);
        Assert.Equal(0, CountPixels(bitmap, first.X, first.Y, first.Width, first.Height, static x => IsHue(x, Blue) || IsHue(x, SKColors.Lime)));
        Assert.Equal(0, CountPixels(bitmap, second.X, second.Y, second.Width, second.Height, static x => IsHue(x, Red)));
        Assert.True(CountPixels(bitmap, layout.GetValueBounds(0).X, layout.GetValueBounds(0).Y, layout.GetValueBounds(0).Width, layout.GetValueBounds(0).Height, static x => IsHue(x, Red)) > 5);
    }

    [Fact]
    public void AMappedRowDoesNotShareTheGradientOfTheSameColor()
    {
        // Arrange
        using var view = Gauge([60, 60.0000000001], new ChartValueMapping { Value = 60, Color = Colors.Red });
        view.ItemsSource = new List<ChartEntry> { new("A", 60, Colors.Blue), new("B", 30, Colors.Red, 50) };
        view.FillMode = ChartFillMode.Gradient;
        view.Thresholds.Add(new ChartThreshold { Value = 10, Color = Colors.Lime });

        // Act
        using var bitmap = view.Paint(300, 120);

        // Assert
        var first = view.ChartLayout.GetTrackBounds(0);
        var second = view.ChartLayout.GetTrackBounds(1);
        Assert.Equal(0, CountPixels(bitmap, first.X, first.Y, first.Width, first.Height, static x => IsHue(x, SKColors.Lime)));
        Assert.True(CountPixels(bitmap, second.X, second.Y, second.Width, second.Height, static x => IsHue(x, SKColors.Lime)) > 100);
    }

    [Fact]
    public void ALevelTakesTheColorOfTheStyle()
    {
        // Arrange
        using var view = Gauge([60], new ChartValueMapping { Value = 60, Level = ChartThresholdLevel.Critical });
        view.ApplyStyle(new ChartStyle { CriticalColor = Colors.Red });

        // Act
        using var bitmap = view.Paint(300, 120);

        // Assert
        var bounds = view.ChartLayout.GetTrackBounds(0);
        Assert.True(IsHue(GetPixel(bitmap, bounds.X + 5, bounds.CenterY), Red));
    }

    [Fact]
    public void ARingShowsTheTextInTheLegendAndTheCenter()
    {
        // Arrange
        using var view = Ring([0, 50], new ChartValueMapping { Value = 0, Text = "Stopped" });
        view.LegendVisible = true;
        view.LegendValueMode = ChartLegendValueMode.Percent;
        view.SelectionMode = ChartSelectionMode.Item;

        // Act
        using var bitmap = view.Paint(400, 240);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(["Stopped", "50%"], layout.Rows.Select(static x => x.PercentText));
        Assert.Equal(["Stopped", "50"], layout.Rows.Select(static x => x.ValueText));
        Assert.Equal(("Stopped", Double.NaN), (layout.Center.Value, layout.Center.Number));
        Assert.Equal(["Stopped", "50%"], layout.RingCenters.Select(static x => x.Value));
        Assert.Equal("C0 Stopped, C1 50", SemanticProperties.GetDescription(view));
    }

    [Fact]
    public void TheTotalInTheCenterIsNotMapped()
    {
        // Arrange
        using var view = Ring([20, 30], new ChartValueMapping { Value = 50, Text = "Full" });
        view.CenterValueMode = ChartCenterValueMode.Total;

        // Act
        using var bitmap = view.Paint(200, 200);

        // Assert
        Assert.Equal("50", view.ChartLayout.Center.Value);
    }

    [Theory]
    [InlineData(ChartRadialBarMode.Basic, ChartFillMode.Solid, false)]
    [InlineData(ChartRadialBarMode.Basic, ChartFillMode.Gradient, false)]
    [InlineData(ChartRadialBarMode.Segmented, ChartFillMode.Solid, false)]
    [InlineData(ChartRadialBarMode.Basic, ChartFillMode.Solid, true)]
    [InlineData(ChartRadialBarMode.Basic, ChartFillMode.Gradient, true)]
    [InlineData(ChartRadialBarMode.Segmented, ChartFillMode.Solid, true)]
    public void AColorPaintsTheWholeRing(ChartRadialBarMode mode, ChartFillMode fill, bool glow)
    {
        // Arrange
        using var view = Ring([60], new ChartValueMapping { Value = 60, Color = Colors.Red });
        view.DisplayMode = mode;
        view.FillMode = fill;
        view.BarGlow = glow;
        view.CenterValueMode = ChartCenterValueMode.None;
        view.LegendVisible = true;
        view.LegendPosition = ChartLegendPosition.Bottom;
        view.Thresholds.Add(new ChartThreshold { Color = Colors.Blue });
        view.Thresholds.Add(new ChartThreshold { Value = 40, Color = Colors.Lime });

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        var marker = view.ChartLayout.Legend.Items[0].Marker;
        Assert.True(CountPixels(bitmap, 0, 0, 300, 300, static x => IsHue(x, Red)) > 1000);
        Assert.Equal(0, CountPixels(bitmap, 0, 0, 300, 300, static x => IsHue(x, Blue) || IsHue(x, SKColors.Lime)));
        Assert.Equal(Red, GetPixel(bitmap, marker.CenterX, marker.CenterY));
    }

    [Fact]
    public void AMappedRingDoesNotShareTheGradientOfTheSameColor()
    {
        // Arrange
        using var view = Ring([], new ChartValueMapping { Value = 100, Color = Colors.Red });
        view.ItemsSource = new List<ChartEntry> { new("A", 50, Color: Colors.Red), new("B", 100, Color: Colors.Red, Maximum: 200) };
        view.FillMode = ChartFillMode.Gradient;
        view.LegendVisible = false;
        view.CenterValueMode = ChartCenterValueMode.None;
        view.Thresholds.Add(new ChartThreshold { Color = Colors.Blue });

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        Assert.True(CountPixels(bitmap, 0, 0, 300, 300, static x => IsHue(x, Red)) > 1000);
        Assert.True(CountPixels(bitmap, 0, 0, 300, 300, static x => IsHue(x, Blue)) > 1000);
    }

    [Fact]
    public void TheThresholdMarkersKeepTheirColorsWithAMappedRing()
    {
        // Arrange
        using var view = Ring([60], new ChartValueMapping { Value = 60, Color = Colors.Red });
        view.FillMode = ChartFillMode.Gradient;
        view.ThresholdMarkersVisible = true;
        view.Thresholds.Add(new ChartThreshold { Color = Colors.Blue });
        view.Thresholds.Add(new ChartThreshold { Value = 40, Color = Colors.Lime });

        // Act
        using var bitmap = view.Paint(300, 300);

        // Assert
        Assert.True(CountPixels(bitmap, 0, 0, 300, 300, static x => IsHue(x, Red)) > 1000);
        Assert.True(CountPixels(bitmap, 0, 0, 300, 300, static x => IsHue(x, Blue)) > 100);
        Assert.True(CountPixels(bitmap, 0, 0, 300, 300, static x => IsHue(x, SKColors.Lime)) > 100);
    }

    [Fact]
    public void MappedRowsDoNotAllocateWhileDrawing()
    {
        // Arrange
        using var gauge = Gauge([50, 60], new ChartValueMapping { Value = 60, Text = "A", Color = Colors.Red });
        using var ring = Ring([50, 60], new ChartValueMapping { Value = 60, Text = "A", Color = Colors.Red });
        using var stat = Stat(60, new ChartValueMapping { Value = 60, Text = "A", Color = Colors.Red });
        gauge.Thresholds.Add(new ChartThreshold { Value = 10, Color = Colors.Lime });
        ring.Thresholds.Add(new ChartThreshold { Value = 10, Color = Colors.Lime });
        using var first = gauge.Paint(360, 240);
        using var second = ring.Paint(360, 240);
        using var third = stat.Paint(360, 240);
        using var plainGauge = Gauge([50, 60]);
        using var plainRing = Ring([50, 60]);
        using var plainStat = Stat(60);
        using var fourth = plainGauge.Paint(360, 240);
        using var fifth = plainRing.Paint(360, 240);
        using var sixth = plainStat.Paint(360, 240);

        // Act & Assert
        Assert.Equal(MeasurePaint(plainGauge), MeasurePaint(gauge));
        Assert.Equal(MeasurePaint(plainRing), MeasurePaint(ring));
        Assert.Equal(MeasurePaint(plainStat), MeasurePaint(stat));
    }

    private static bool IsHue(SKColor color, SKColor expected)
    {
        color.ToHsl(out var hue, out var saturation, out _);
        expected.ToHsl(out var other, out _, out _);
        var distance = Math.Abs(hue - other);
        return (color.Alpha > 40) && (saturation > 50) && (Math.Min(distance, 360 - distance) < 20);
    }

    private static TestClamStatView Stat(double value, params ChartValueMapping[] mappings) =>
        new() { Value = value, Culture = CultureInfo.GetCultureInfo("en-US"), ValueMappings = new ObservableCollection<ChartValueMapping>(mappings) };

    private static TestClamBarGaugeView Gauge(IEnumerable<double> values, params ChartValueMapping[] mappings) =>
        new() { ItemsSource = values, Culture = CultureInfo.GetCultureInfo("en-US"), ValueMappings = new ObservableCollection<ChartValueMapping>(mappings) };

    private static TestClamRadialBarView Ring(IEnumerable<double> values, params ChartValueMapping[] mappings) =>
        new() { ItemsSource = values.Select(static (x, i) => new ChartEntry($"C{i}", x)).ToList(), Culture = CultureInfo.GetCultureInfo("en-US"), LegendVisible = false, ValueMappings = new ObservableCollection<ChartValueMapping>(mappings) };
}
