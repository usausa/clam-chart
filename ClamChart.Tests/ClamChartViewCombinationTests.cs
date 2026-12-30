namespace ClamChart.Tests;

using System.Collections.ObjectModel;

using ClamChart.Data;

using SkiaSharp;

public sealed class ClamChartViewCombinationTests
{
    public static TheoryData<Feature, ChartOrientation, ChartAxisTarget> Cases { get; } =
        new(from feature in Enum.GetValues<Feature>()
            from orientation in Enum.GetValues<ChartOrientation>()
            from axis in Enum.GetValues<ChartAxisTarget>()
            select new TheoryDataRow<Feature, ChartOrientation, ChartAxisTarget>(feature, orientation, axis));

    [Theory]
    [MemberData(nameof(Cases))]
    public void AStreamedChartEqualsAFreshChart(Feature feature, ChartOrientation orientation, ChartAxisTarget axis)
    {
        // Arrange
        var items = new ObservableCollection<Item>(Items(0, 40));
        using var view = Create(feature, orientation, axis, items);
        view.OnAttached();
        using var first = view.Paint(360, 320);
        using var fresh = Create(feature, orientation, axis, [.. Items(10, 40)]);

        // Act
        for (var i = 0; i < 10; i++)
        {
            items.RemoveAt(0);
            items.Add(new Item(40 + i));
            using var frame = view.Paint(360, 320);
        }

        // Assert
        using var streamed = view.Paint(360, 320);
        using var expected = fresh.Paint(360, 320);
        Assert.NotEqual(first.Bytes, streamed.Bytes);
        Assert.Equal(expected.Bytes, streamed.Bytes);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ChangingTheColorsEqualsAFreshChart(Feature feature, ChartOrientation orientation, ChartAxisTarget axis)
    {
        // Arrange
        using var view = Create(feature, orientation, axis, [.. Items(0, 40)]);
        using var light = view.Paint(360, 320);
        using var fresh = Create(feature, orientation, axis, [.. Items(0, 40)]);
        fresh.ApplyStyle(ChartStyles.Dark);

        // Act
        view.ApplyStyle(ChartStyles.Dark);
        using var dark = view.Paint(360, 320);

        // Assert
        using var expected = fresh.Paint(360, 320);
        Assert.NotEqual(light.Bytes, dark.Bytes);
        Assert.Equal(expected.Bytes, dark.Bytes);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void AnImageEqualsTheScreen(Feature feature, ChartOrientation orientation, ChartAxisTarget axis)
    {
        // Arrange
        using var view = Create(feature, orientation, axis, [.. Items(0, 40)]);
        using var before = view.Paint(200, 160);
        using var fresh = Create(feature, orientation, axis, [.. Items(0, 40)]);
        using var expected = fresh.Paint(360, 320);

        // Act
        using var image = view.RenderToImage(new Size(360, 320), 2);

        // Assert
        using var bitmap = SKBitmap.FromImage(image);
        using var after = view.Paint(200, 160);
        Assert.Equal(expected.Bytes, bitmap.Bytes);
        Assert.Equal(before.Bytes, after.Bytes);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void HidingAndShowingASeriesRestoresTheChart(Feature feature, ChartOrientation orientation, ChartAxisTarget axis)
    {
        // Arrange
        using var view = Create(feature, orientation, axis, [.. Items(0, 40)]);
        using var before = view.Paint(360, 320);

        // Act
        view.Series[1].IsVisible = false;
        using var hidden = view.Paint(360, 320);
        view.Series[1].IsVisible = true;
        using var after = view.Paint(360, 320);

        // Assert
        Assert.NotEqual(before.Bytes, hidden.Bytes);
        Assert.Equal(before.Bytes, after.Bytes);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ClearingTheSelectionRestoresTheChart(Feature feature, ChartOrientation orientation, ChartAxisTarget axis)
    {
        // Arrange
        using var view = Create(feature, orientation, axis, [.. Items(0, 40)]);
        view.SelectionMode = ChartSelectionMode.Item;
        using var before = view.Paint(360, 320);

        // Act
        view.SelectedItem = ((IList<Item>)view.Series[1].ItemsSource!)[3];
        using var selected = view.Paint(360, 320);
        view.SelectedItem = null;
        using var after = view.Paint(360, 320);

        // Assert
        Assert.NotEqual(before.Bytes, selected.Bytes);
        Assert.Equal(before.Bytes, after.Bytes);
    }

    private static IEnumerable<Item> Items(int start, int count) => Enumerable.Range(start, count).Select(static x => new Item(x));

    private static TestClamChartView Create(Feature feature, ChartOrientation orientation, ChartAxisTarget axis, IList<Item> items)
    {
        var view = new TestClamChartView
        {
            Orientation = orientation,
            AnimationEnabled = false,
            LegendVisible = true,
            YAxis = new NumericAxis(),
            SecondaryYAxis = new NumericAxis()
        };
        switch (feature)
        {
            case Feature.Band:
                view.Series.Add(new RangeAreaSeries { LowKey = "Low", HighKey = "High" });
                view.Series.Add(new RangeAreaSeries { LowKey = "Low", HighKey = "Value" });
                break;
            case Feature.ColorKeyBars:
                view.Series.Add(new BarSeries { YKey = "High", ColorKey = "Rate", FillMode = ChartFillMode.Gradient });
                view.Series.Add(new BarSeries { YKey = "Value", ColorKey = "Rate" });
                break;
            case Feature.ColorKeyPercent:
                view.StackMode = ChartStackMode.Percent;
                view.Series.Add(new BarSeries { YKey = "High", StackGroup = "A", ColorKey = "Rate" });
                view.Series.Add(new BarSeries { YKey = "Value", StackGroup = "A", ColorKey = "Rate", FillMode = ChartFillMode.Gradient });
                break;
            case Feature.ColorKeyBubbles:
                view.Series.Add(new BubbleSeries { YKey = "High", SizeKey = "High", ColorKey = "Rate" });
                view.Series.Add(new ScatterSeries { YKey = "Value", ColorKey = "Rate" });
                break;
            case Feature.GradientAreas:
                view.Series.Add(new AreaSeries { YKey = "High", FillMode = ChartFillMode.Gradient, DashPattern = [4, 2] });
                view.Series.Add(new AreaSeries { YKey = "Value", FillMode = ChartFillMode.Gradient, BaselineValue = 10 });
                break;
            case Feature.RotatedLabels:
                view.XAxis = new CategoryAxis { LabelRotation = 45 };
                view.Series.Add(new BarSeries { YKey = "High" });
                view.Series.Add(new BarSeries { YKey = "Value" });
                break;
            default:
                view.LegendValues = ChartLegendValues.Total | ChartLegendValues.Range | ChartLegendValues.Difference;
                view.Series.Add(new LineSeries { YKey = "High" });
                view.Series.Add(new LineSeries { YKey = "Value" });
                break;
        }

        foreach (var series in view.Series)
        {
            series.ItemsSource = items;
            series.ValueAccessors = Item.Accessors;
            series.XKey = feature == Feature.RotatedLabels ? "Name" : "Time";
            series.YAxis = axis;
            if (series is BarSeries or ScatterSeries)
            {
                series.Thresholds.Add(new ChartThreshold { Value = Double.NegativeInfinity, Level = ChartThresholdLevel.Critical });
                series.Thresholds.Add(new ChartThreshold { Value = 0, Level = ChartThresholdLevel.Good });
            }
        }

        return view;
    }

    public enum Feature
    {
        Band,
        ColorKeyBars,
        ColorKeyPercent,
        ColorKeyBubbles,
        GradientAreas,
        RotatedLabels,
        LegendValues
    }

    private sealed record Item(int Index)
    {
        public static ChartAccessorCollection<Item> Accessors { get; } = new()
        {
            { "Time", static x => new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(x.Index) },
            { "Name", static x => $"Branch {x.Index % 60}" },
            { "Value", static x => x.Index % 11 == 5 ? null : (Math.Sin(x.Index / 4d) * 40) + x.Index },
            { "Low", static x => (Math.Sin(x.Index / 4d) * 40) - 15 },
            { "High", static x => (Math.Cos(x.Index / 5d) * 30) + 20 },
            { "Rate", static x => x.Index % 7 == 3 ? null : (x.Index % 5) - 2 }
        };
    }
}
