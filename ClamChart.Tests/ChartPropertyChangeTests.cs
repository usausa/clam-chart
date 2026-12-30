namespace ClamChart.Tests;

using ClamChart.Tests.Data;

using SkiaSharp;

[Collection(nameof(ClamChartSettings))]
public sealed class ChartPropertyChangeTests
{
    private static readonly DateTime Origin = new(2026, 10, 22, 0, 0, 0);

    [Theory]
    [InlineData(ChartStatColorMode.Value)]
    [InlineData(ChartStatColorMode.Background)]
    [InlineData(ChartStatColorMode.Indicator)]
    public void StatUsesTheStateColorChangedAfterItWasDrawn(ChartStatColorMode mode)
    {
        TestClamStatView Create()
        {
            var view = Prepare(new TestClamStatView { Title = "CPU", Value = 95, ColorMode = mode });
            view.Thresholds.Add(new ChartThreshold { Value = 90, Level = ChartThresholdLevel.Critical });
            return view;
        }

        AssertChange(Create, static x => x.ApplyStyle(ChartStyles.Dark), static x => x.Paint(200, 100));
    }

    [Theory]
    [InlineData("Mapping")]
    [InlineData("Threshold")]
    [InlineData("Number")]
    public void StateTimelineUsesTheStateColorsChangedAfterItWasDrawn(string kind)
    {
        TestClamStateTimelineView Create()
        {
            var view = Prepare(new TestClamStateTimelineView
            {
                ContentPadding = new Thickness(0),
                TrackballMode = ChartTrackballMode.Touch,
                LegendVisible = true,
                ValueAccessors = TestStateItem.Accessors,
                RowKey = "server",
                StartKey = "start",
                StateKey = kind == "Mapping" ? "state" : "level",
                Maximum = Origin.AddHours(4)
            });
            view.ItemsSource = kind == "Mapping"
                ? new List<TestStateItem> { new("web", Origin, "Running"), new("web", Origin.AddHours(2), "Stopped") }
                : new List<TestStateItem> { new("web", Origin, null, Level: 10), new("web", Origin.AddHours(1), null, Level: 50), new("web", Origin.AddHours(2), null, Level: 95) };
            if (kind == "Mapping")
            {
                view.ValueMappings.Add(new ChartValueMapping { Value = "Stopped", Level = ChartThresholdLevel.Critical });
            }
            else if (kind == "Threshold")
            {
                view.Thresholds.Add(new ChartThreshold { Value = 40, Level = ChartThresholdLevel.Good });
                view.Thresholds.Add(new ChartThreshold { Value = 90, Level = ChartThresholdLevel.Critical });
            }

            return view;
        }

        SKBitmap Paint(TestClamStateTimelineView view)
        {
            view.Paint(300, 150).Dispose();
            if (!view.IsTracking)
            {
                view.OnTrackStarted(new Point(250, 40));
            }

            return view.Paint(300, 150);
        }

        AssertChange(Create, static x => x.ApplyStyle(ChartStyles.Dark), Paint);
    }

    [Fact]
    public void StatUsesTheEmptyTextChangedAfterItWasDrawn()
    {
        AssertChange(static () => Prepare(new TestClamStatView { Title = "CPU", Value = Double.NaN, EmptyText = "Loading" }), static x => x.EmptyText = "No data", static x => x.Paint(200, 100));
    }

    [Fact]
    public void RadarKeepsRoomForTheMarkerKnockoutChangedAfterItWasDrawn()
    {
        static TestClamRadarChartView Create()
        {
            var view = Prepare(new TestClamRadarChartView());
            view.Series.Add(new RadarSeries { ItemsSource = CreateSales(5), ValueAccessors = TestSalesItem.Accessors, XKey = "month", YKey = "sales" });
            return view;
        }

        AssertChange(Create, static x => x.MarkerKnockout = 30, static x => x.Paint(300, 300));
    }

    [Fact]
    public void RadialBarDrawsPlainThresholdMarkersAfterGradientBars()
    {
        static TestClamRadialBarView Create()
        {
            var view = Prepare(new TestClamRadialBarView { ItemsSource = CreateSales(1), ValueAccessors = TestSalesItem.Accessors, LabelKey = "month", ValueKey = "sales", FillMode = ChartFillMode.Gradient });
            view.Thresholds.Add(new ChartThreshold { Value = 20, Level = ChartThresholdLevel.Good });
            view.Thresholds.Add(new ChartThreshold { Value = 40, Level = ChartThresholdLevel.Critical });
            return view;
        }

        static void Change(TestClamRadialBarView view)
        {
            view.FillMode = ChartFillMode.Solid;
            view.ThresholdMarkersVisible = true;
        }

        AssertChange(Create, Change, static x => x.Paint(200, 200));
    }

    [Fact]
    public void InvalidateAsksTheLabelFormatterAgain()
    {
        var unit = "a";
        TestClamChartView Create()
        {
            var view = Prepare(new TestClamChartView { YAxis = new NumericAxis { LabelFormatter = x => x.ToString("F0", CultureInfo.InvariantCulture) + unit } });
            view.Series.Add(new LineSeries { ItemsSource = CreateSales(5), ValueAccessors = TestSalesItem.Accessors, XKey = "month", YKey = "sales" });
            return view;
        }

        void Change(TestClamChartView view)
        {
            unit = "KKK";
            view.Invalidate();
        }

        AssertChange(Create, Change, static x => x.Paint(300, 200));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TooltipFormatterCanChangeAfterTheTrackedSeriesWasReplaced(bool visible)
    {
        // Arrange
        using var chart = Prepare(new TestClamChartView { TrackballMode = ChartTrackballMode.Touch, TooltipVisible = visible });
        chart.Series.Add(new LineSeries { ItemsSource = CreateSales(10), ValueAccessors = TestSalesItem.Accessors, XKey = "month", YKey = "sales" });
        chart.Series.Add(new LineSeries { ItemsSource = CreateSales(10), ValueAccessors = TestSalesItem.Accessors, XKey = "month", YKey = "sales" });
        chart.Paint(300, 300).Dispose();
        chart.OnTrackStarted(new Point(280, 120));
        using var radar = Prepare(new TestClamRadarChartView { TrackballMode = ChartTrackballMode.Touch, TooltipVisible = visible });
        radar.Series.Add(new RadarSeries { ItemsSource = CreateSales(10), ValueAccessors = TestSalesItem.Accessors, XKey = "month", YKey = "sales" });
        radar.Series.Add(new RadarSeries { ItemsSource = CreateSales(10), ValueAccessors = TestSalesItem.Accessors, XKey = "month", YKey = "sales" });
        radar.Paint(300, 300).Dispose();
        radar.OnTrackStarted(new Point(110, 90));

        // Act
        chart.Series.RemoveAt(1);
        chart.Series[0] = new LineSeries { ItemsSource = CreateSales(2), ValueAccessors = TestSalesItem.Accessors, XKey = "month", YKey = "sales" };
        chart.TooltipFormatter = static x => x.Y + "!";
        chart.TooltipVisible = true;
        radar.Series.RemoveAt(1);
        radar.Series[0] = new RadarSeries { ItemsSource = CreateSales(2), ValueAccessors = TestSalesItem.Accessors, XKey = "month", YKey = "sales" };
        radar.TooltipFormatter = static x => x.Y + "!";
        radar.TooltipVisible = true;

        // Assert
        chart.Paint(300, 300).Dispose();
        radar.Paint(300, 300).Dispose();
        Assert.EndsWith("!", chart.GetTrackingText(0, 1).Text, StringComparison.Ordinal);
    }

    private static void AssertChange<T>(Func<T> create, Action<T> change, Func<T, SKBitmap> paint)
        where T : ChartViewBase
    {
        // Arrange
        using var view = create();
        using var before = paint(view);

        // Act
        change(view);
        using var actual = paint(view);

        // Assert
        using var fresh = create();
        change(fresh);
        using var expected = paint(fresh);
        Assert.False(expected.Bytes.AsSpan().SequenceEqual(before.Bytes));
        Assert.True(expected.Bytes.AsSpan().SequenceEqual(actual.Bytes));
    }

    private static T Prepare<T>(T view)
        where T : ChartViewBase
    {
        view.AnimationDriver = new TestAnimationDriver();
        view.EntranceAnimation = ChartEntranceAnimation.None;
        view.Culture = CultureInfo.InvariantCulture;
        view.OnAttached();
        return view;
    }

    private static List<TestSalesItem> CreateSales(int count) => Enumerable.Range(0, count).Select(static x => new TestSalesItem { Month = $"C{x}", Sales = 50 + (10 * (x % 3)) }).ToList();
}
