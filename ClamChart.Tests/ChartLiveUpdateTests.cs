namespace ClamChart.Tests;

using ClamChart.Tests.Data;

[Collection(nameof(ClamChartSettings))]
public sealed class ChartLiveUpdateTests
{
    private const int Updates = 400;

    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

    public static TheoryData<string, double> Cases()
    {
        var cases = new TheoryData<string, double>();
        foreach (var name in new[] { "Line", "FixedLine", "NullLine", "Bar", "FixedBar", "Scatter", "Pie", "RadialBar", "BarGauge", "Sparkline", "SparklineBar" })
        {
            cases.Add(name, 0.2);
            cases.Add(name, 0.9);
        }

        return cases;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void UpdatesFasterThanTheAnimationDoNotCollectRemovedPoints(string name, double progress)
    {
        // Arrange
        var source = new ObservableCollection<TestSalesItem>(Enumerable.Range(0, 20).Select(CreateEntry));
        var (view, count, animation) = Create(name, source);
        using (view)
        {
            var driver = new TestAnimationDriver();
            view.AnimationDriver = driver;
            view.OnAttached();
            Layout(view);
            driver.Finish(animation);
            var most = 0;

            // Act
            for (var i = 0; i < Updates; i++)
            {
                source.RemoveAt(0);
                source.Add(CreateEntry(source.Count + i + 1));
                Layout(view);
                most = Math.Max(most, count());
                driver.Frame(animation, progress);
            }

            driver.Finish(animation);

            // Assert
            Assert.InRange(most, 1, 80);
        }
    }

    [Fact]
    public void RemovedPointsThatAreStillShownKeepMoving()
    {
        // Arrange
        var source = new ObservableCollection<TestSalesItem>(Enumerable.Range(0, 20).Select(CreateEntry));
        using var view = new TestClamChartView();
        view.Series.Add(new BarSeries { ItemsSource = source, ValueAccessors = TestSalesItem.Accessors, XKey = "month", YKey = "sales" });
        var driver = new TestAnimationDriver();
        view.AnimationDriver = driver;
        view.OnAttached();
        Layout(view);
        driver.Finish("ClamChartViewData");
        view.AnimationEasing = Easing.Linear;

        // Act
        for (var i = 0; i < 3; i++)
        {
            source.RemoveAt(0);
            source.Add(CreateEntry(20 + i));
            Layout(view);
            driver.Frame("ClamChartViewData", 0.1);
        }

        // Assert
        var geometry = view.Interpolator.GetGeometry(view.ChartLayout, 0);
        Assert.Equal(23, geometry.Count);
        Assert.Equal(CreateEntry(0).Sales, geometry.Value[0]);
        Assert.True(geometry.X[2] > 0);
    }

    private static (ChartViewBase View, Func<int> Count, string Animation) Create(string name, IEnumerable<TestSalesItem> source)
    {
        switch (name)
        {
            case "Pie":
                var pie = new TestClamPieChartView { ItemsSource = source, ValueAccessors = TestSalesItem.Accessors, LabelKey = "month", ValueKey = "sales" };
                return (pie, () => pie.Interpolator.Count, "ClamPieChartViewData");
            case "RadialBar":
                var radial = new TestClamRadialBarView { ItemsSource = source, ValueAccessors = TestSalesItem.Accessors, LabelKey = "month", ValueKey = "sales" };
                return (radial, () => radial.Interpolator.Count, "ClamRadialBarViewData");
            case "BarGauge":
                var gauge = new TestClamBarGaugeView { ItemsSource = source, ValueAccessors = TestSalesItem.Accessors, LabelKey = "month", ValueKey = "sales" };
                return (gauge, () => gauge.Interpolator.Count, "ClamBarGaugeViewData");
            case "Sparkline":
            case "SparklineBar":
                var sparkline = new TestClamSparklineView { ItemsSource = source, ValueAccessors = TestSalesItem.Accessors, ValueKey = "sales", Kind = name == "Sparkline" ? ChartSparklineKind.Line : ChartSparklineKind.Bar };
                return (sparkline, () => sparkline.Interpolator.Display.Count, "ClamSparklineViewData");
            default:
                var chart = new TestClamChartView();
                chart.Series.Add(CreateSeries(name, source));
                if (name.StartsWith("Fixed", StringComparison.Ordinal))
                {
                    chart.XAxis = new DateTimeAxis { Minimum = Start.AddDays(-1), Maximum = Start.AddDays(1) };
                }

                return (chart, () => chart.Interpolator.GetGeometry(chart.ChartLayout, 0).Count, "ClamChartViewData");
        }
    }

    private static ChartSeries CreateSeries(string name, IEnumerable<TestSalesItem> source)
    {
        ChartSeries series = name switch
        {
            "Bar" or "FixedBar" => new BarSeries(),
            "Scatter" => new ScatterSeries(),
            _ => new LineSeries()
        };
        series.ItemsSource = source;
        series.ValueAccessors = TestSalesItem.Accessors;
        series.XKey = name is "FixedLine" or "FixedBar" or "Scatter" ? "date" : "month";
        series.YKey = name == "NullLine" ? "target" : "sales";
        return series;
    }

    private static TestSalesItem CreateEntry(int index) => new() { Month = $"C{index}", Sales = 50 + index + (20 * Math.Sin(index / 3d)), Date = Start.AddMinutes(index) };

    private static void Layout(ChartViewBase view)
    {
        TestDispatcher.Current.RunPending();
        view.Frame = new Rect(0, 0, 360, 240);
        view.EnsureLayout();
    }
}
