namespace ClamChart.Tests;

using ClamChart.Tests.Data;

using SkiaSharp.Views.Maui;

public sealed class ChartTimeZoneTests
{
    private static readonly DateTime Fall = new(2026, 11, 1, 4, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime Spring = new(2026, 3, 8, 5, 0, 0, DateTimeKind.Utc);

    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    private static readonly TimeZoneInfo Santiago = TimeZoneInfo.FindSystemTimeZoneById("America/Santiago");

    private static readonly DateTime SpringInSantiago = new(2026, 9, 6, 4, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PointsKeepTheirOrderAndTheirGapsOverAChange(bool spring)
    {
        // Arrange
        using var view = Line(spring ? Spring : Fall, 13, 30);

        // Act
        using var bitmap = view.Paint(600, 240);

        // Assert
        var layout = view.ChartLayout;
        var x = layout.Geometries[0].X.ToArray().Select(layout.XAxis.ToPixel).ToArray();
        Assert.True(layout.Geometries[0].IsSorted);
        Assert.Single(x.Zip(x.Skip(1), static (a, b) => Math.Round(b - a, 1)).Distinct());
    }

    [Theory]
    [InlineData(false, "00:00 01:00 01:00 02:00 03:00 04:00 05:00")]
    [InlineData(true, "00:00 01:00 03:00 04:00 05:00 06:00 07:00")]
    public void TicksAreWrittenOnTheClockOfTheZone(bool spring, string expected)
    {
        // Arrange
        using var view = Line(spring ? Spring : Fall, 13, 30);
        view.XAxis = new DateTimeAxis { LabelFormatter = static x => x.ToString("HH:mm", CultureInfo.InvariantCulture) };

        // Act
        using var bitmap = view.Paint(600, 240);

        // Assert
        var axis = view.ChartLayout.XAxis;
        Assert.Equal(expected, String.Join(' ', axis.Labels.Select(static x => x.Text)));
        Assert.Single(axis.Ticks.Zip(axis.Ticks.Skip(1), static (a, b) => b - a).Distinct());
    }

    [Theory]
    [InlineData(ChartDateTimeIntervalType.Days, 1, "10/30 10/31 11/1 11/2 11/3")]
    [InlineData(ChartDateTimeIntervalType.Hours, 12, "10/30 00 10/30 12 10/31 00 10/31 12 11/1 00 11/1 12 11/2 00 11/2 12 11/3 00")]
    public void LongTicksStayOnTheClockAfterAChange(ChartDateTimeIntervalType unit, double interval, string expected)
    {
        // Arrange
        using var view = Line(new DateTime(2026, 10, 30, 4, 0, 0, DateTimeKind.Utc), 2, 97 * 60);
        var format = unit == ChartDateTimeIntervalType.Days ? "M/d" : "M/d HH";
        view.XAxis = new DateTimeAxis { IntervalType = unit, Interval = interval, LabelFormatter = x => x.ToString(format, CultureInfo.InvariantCulture) };

        // Act
        using var bitmap = view.Paint(1200, 240);

        // Assert
        Assert.Equal(expected, String.Join(' ', view.ChartLayout.XAxis.Labels.Select(static x => x.Text)));
    }

    [Fact]
    public void TheTrackballReachesEveryPointOfARepeatedHour()
    {
        // Arrange
        using var view = Line(Fall, 13, 30);
        view.TrackballMode = ChartTrackballMode.Touch;
        using var bitmap = view.Paint(600, 240);
        var plot = view.ChartLayout.PlotBounds;
        var found = new SortedDictionary<int, string?>();

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, new Point(plot.X, 100), 0);
        for (var x = plot.X; x <= plot.Right; x += 0.5)
        {
            view.HandleTouch(1, SKTouchAction.Moved, new Point(x, 100), 1);
            found[view.TrackedIndex] = view.TooltipHeader;
        }

        // Assert
        Assert.Equal(Enumerable.Range(0, 13), found.Keys);
        Assert.Equal(["00:00", "00:30", "01:00", "01:30", "01:00", "01:30", "02:00"], found.Values.Take(7));
    }

    [Fact]
    public void AWindowFollowsTheNewestPointThroughTheRepeatedHour()
    {
        // Arrange
        using var view = Line(Fall.AddHours(1), 16, 5);
        view.XAxis = new DateTimeAxis { WindowSize = TimeSpan.FromMinutes(30) };

        // Act
        using var bitmap = view.Paint(600, 240);

        // Assert
        var scale = view.ChartLayout.XAxis.Scale;
        Assert.Equal(Fall.AddHours(1).AddMinutes(75).Ticks, scale.Maximum);
        Assert.Equal(TimeSpan.FromMinutes(30).Ticks, scale.Span);
    }

    [Fact]
    public void TimesWithoutAKindAreReadOnTheClockOfTheZone()
    {
        // Arrange
        var local = new DateTime(2026, 7, 1, 9, 0, 0);
        using var view = Line(local, 5, 60);
        view.XAxis = new DateTimeAxis { Minimum = local, Maximum = local.AddHours(4) };
        view.Annotations.Add(new ChartReferenceLine { Axis = ChartAnnotationAxis.X, Time = local.AddHours(1) });
        view.Annotations.Add(new ChartReferenceBand { Axis = ChartAnnotationAxis.X, StartTime = local.AddHours(2), EndTime = local.AddHours(3) });

        // Act
        using var bitmap = view.Paint(600, 240);

        // Assert
        var utc = local.AddHours(4).Ticks;
        var layout = view.ChartLayout;
        Assert.Equal(utc, layout.Geometries[0].X[0]);
        Assert.Equal((utc, utc + TimeSpan.FromHours(4).Ticks), (layout.XAxis.Scale.Minimum, layout.XAxis.Scale.Maximum));
        Assert.Equal([utc + TimeSpan.TicksPerHour, utc + (TimeSpan.TicksPerHour * 2)], layout.Annotations.Select(static x => x.FromTicks));
        Assert.Equal("09:00", layout.XAxis.Labels[0].Text);
    }

    [Fact]
    public void TimesAreReportedOnTheClockOfTheZone()
    {
        // Arrange
        using var view = Line(Fall, 5, 60);
        view.TrackballMode = ChartTrackballMode.Touch;
        view.SelectionMode = ChartSelectionMode.Item;
        var tapped = new List<object?>();
        var tracked = new List<object?>();
        view.ItemTapped += (_, e) => tapped.Add(e.X);
        view.TrackingStarted += (_, e) => tracked.AddRange([e.X, e.Points[0].X]);
        using var bitmap = view.Paint(600, 240);
        var layout = view.ChartLayout;
        var point = new Point(layout.XAxis.ToPixel(Fall.AddHours(2).Ticks), layout.YAxis.ToPixel(2));

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
        view.HandleTouch(1, SKTouchAction.Released, point, 10);

        // Assert
        var expected = new DateTime(2026, 11, 1, 1, 0, 0);
        Assert.Equal([expected], tapped);
        Assert.Equal([expected, expected], tracked.Take(2));
    }

    [Fact]
    public void ChangingTheZoneWritesTheTicksAgain()
    {
        // Arrange
        using var view = Line(Fall, 5, 60);
        using var first = view.Paint(600, 240);
        var before = view.ChartLayout.XAxis.Labels[0].Text;

        // Act
        view.TimeZone = TimeZoneInfo.Utc;
        using var second = view.Paint(600, 240);

        // Assert
        Assert.Equal("11/1", before);
        Assert.Equal("04:00", view.ChartLayout.XAxis.Labels[0].Text);
    }

    [Fact]
    public void TheZoneOfTheDeviceIsUsedUnlessOneIsGiven()
    {
        // Arrange
        using var view = Line(Fall, 5, 60);
        view.TimeZone = null;

        // Act
        using var bitmap = view.Paint(600, 240);

        // Assert
        var expected = Fall.ToLocalTime();
        Assert.Equal(new DateTime(expected.Ticks), view.ChartLayout.XAxis.Options.Clock.ToZoneTime(view.ChartLayout.Geometries[0].X[0]));
    }

    [Theory]
    [InlineData("Asia/Tokyo")]
    [InlineData("America/New_York")]
    public void AnAxisWithoutValuesStartsAtMidnightOfTheZone(string zone)
    {
        // Arrange
        using var view = Line(Fall, 3, 30);
        view.TimeZone = TimeZoneInfo.FindSystemTimeZoneById(zone);
        view.Series[0].IsVisible = false;

        // Act
        using var bitmap = view.Paint(600, 240);

        // Assert
        Assert.Equal("00:00:00", view.ChartLayout.XAxis.Labels[0].Text);
    }

    [Fact]
    public void ASinglePointIsPaddedByTheUnitOfItsClock()
    {
        // Arrange
        using var view = Line(Fall, 1, 60);

        // Act
        using var bitmap = view.Paint(600, 240);

        // Assert
        Assert.Equal(TimeSpan.TicksPerDay * 2, view.ChartLayout.XAxis.Scale.Span);
    }

    [Fact]
    public void StatesKeepTheirOrderAndTheirLengthsOverAChange()
    {
        // Arrange
        using var view = Timeline(
        [
            new("web", Fall, "Running"),
            new("web", Fall.AddHours(1.5), "Stopped"),
            new("web", Fall.AddMinutes(130), "Paused"),
            new("web", Fall.AddHours(3), "Running", Fall.AddHours(4))
        ]);

        // Act
        using var bitmap = view.Paint(600, 120);

        // Assert
        Assert.Equal(["Running 1h 30m", "Stopped 40m", "Paused 50m", "Running 1h"], Segments(view));
    }

    [Fact]
    public void StatesReportTheClockOfTheZone()
    {
        // Arrange
        using var view = Timeline([new("web", Fall, "Running"), new("web", Fall.AddHours(1), "Stopped"), new("web", Fall.AddHours(2), "Running", Fall.AddHours(4))]);
        view.TrackballMode = ChartTrackballMode.Touch;
        view.Minimum = new DateTime(2026, 11, 1);
        view.Maximum = new DateTime(2026, 11, 1, 3, 0, 0);
        object? tapped = null;
        view.ItemTapped += (_, e) => tapped = e.X;
        using var bitmap = view.Paint(600, 120);
        var layout = view.ChartLayout;
        var point = new Point(layout.Axis.ToPixel(Fall.AddHours(2.5).Ticks), layout.Plot.Y + (layout.Plot.Height / 2));

        // Act
        view.HandleTouch(1, SKTouchAction.Pressed, point, 0);
        var header = view.TooltipHeader;
        view.HandleTouch(1, SKTouchAction.Released, point, 10);

        // Assert
        Assert.Equal((Fall.Ticks, Fall.AddHours(4).Ticks), (layout.Axis.Scale.Minimum, layout.Axis.Scale.Maximum));
        Assert.Equal(new DateTime(2026, 11, 1, 1, 0, 0), tapped);
        Assert.Equal("01:00 – 03:00", header);
    }

    [Fact]
    public void ACalendarPlacesTimesOnTheDatesOfTheZone()
    {
        // Arrange
        using var view = Heatmap([new(Fall.AddHours(-1), 1), new(Fall.AddHours(25), 2)]);
        view.LayoutMode = ChartHeatmapLayoutMode.Calendar;

        // Act
        using var bitmap = view.Paint(400, 200);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(new DateTime(2026, 10, 31), layout.GetDate(layout.FindCellOfIndex(0)));
        Assert.Equal(new DateTime(2026, 11, 2), layout.GetDate(layout.FindCellOfIndex(1)));
    }

    [Theory]
    [InlineData(1, "00:00 01:00 01:00 02:00")]
    [InlineData(24, "11/01/2026 11/02/2026 11/03/2026 11/04/2026")]
    public void TheColumnsOfAMatrixAreNamedOnTheClockOfTheZone(int hours, string expected)
    {
        // Arrange
        var local = new DateTime(2026, 11, 1);
        using var view = Heatmap([.. Enumerable.Range(0, 4).Select(i => new ChartTimePoint(hours == 1 ? Fall.AddHours(i) : local.AddDays(i), i))]);

        // Act
        using var bitmap = view.Paint(400, 200);

        // Assert
        Assert.Equal(expected, String.Join(' ', view.ChartLayout.ColumnNames));
        Assert.Equal(hours == 1 ? new DateTime(2026, 11, 1, 1, 0, 0) : local.AddDays(2), view.ChartLayout.GetCellX(2));
    }

    [Fact]
    public void DailyColumnsStayDatesWhereADayIsShort()
    {
        // Arrange
        using var view = Heatmap([.. Enumerable.Range(6, 4).Select(static i => new ChartTimePoint(new DateTime(2026, 3, i), i))]);

        // Act
        using var bitmap = view.Paint(400, 200);

        // Assert
        Assert.Equal(["03/06/2026", "03/07/2026", "03/08/2026", "03/09/2026"], view.ChartLayout.ColumnNames);
    }

    [Theory]
    [InlineData(ChartDateTimeIntervalType.Days, 1, "9/4 9/5 9/6 9/7 9/8")]
    [InlineData(ChartDateTimeIntervalType.Hours, 12, "9/4 12:00 9/5 12:00 9/6 12:00 9/7 12:00 9/8")]
    public void ADayThatStartsAfterMidnightHasItsTick(ChartDateTimeIntervalType unit, double interval, string expected)
    {
        // Arrange
        using var view = Line(new DateTime(2026, 9, 4, 4, 0, 0, DateTimeKind.Utc), 2, 95 * 60);
        view.TimeZone = Santiago;
        view.XAxis = new DateTimeAxis { IntervalType = unit, Interval = interval };

        // Act
        using var bitmap = view.Paint(1200, 240);

        // Assert
        var axis = view.ChartLayout.XAxis;
        Assert.Equal(expected, String.Join(' ', axis.Labels.Select(static x => x.Text)));
        Assert.Contains(SpringInSantiago.Ticks, axis.Ticks);
    }

    [Theory]
    [InlineData(1, "22:00 23:00 9/6 02:00 03:00")]
    [InlineData(3, "9/6 03:00")]
    public void TheFirstHourOfADayIsWrittenAsItsDateOnce(double interval, string expected)
    {
        // Arrange
        using var view = Line(SpringInSantiago.AddHours(-2), 2, 4 * 60);
        view.TimeZone = Santiago;
        view.XAxis = new DateTimeAxis { IntervalType = ChartDateTimeIntervalType.Hours, Interval = interval };

        // Act
        using var bitmap = view.Paint(1200, 240);

        // Assert
        Assert.Equal(expected, String.Join(' ', view.ChartLayout.XAxis.Labels.Select(static x => x.Text)));
    }

    [Fact]
    public void AnAxisThatStartsWithSuchADayHasItsTick()
    {
        // Arrange
        using var view = Line(SpringInSantiago, 2, 47 * 60);
        view.TimeZone = Santiago;
        view.XAxis = new DateTimeAxis { IntervalType = ChartDateTimeIntervalType.Days, Interval = 1 };

        // Act
        using var bitmap = view.Paint(1200, 240);

        // Assert
        Assert.Equal("9/6 9/7 9/8", String.Join(' ', view.ChartLayout.XAxis.Labels.Select(static x => x.Text)));
    }

    [Fact]
    public void AMonthThatStartsAfterMidnightHasItsTick()
    {
        // Arrange
        using var view = Line(new DateTime(2017, 9, 1, 4, 0, 0, DateTimeKind.Utc), 2, 61 * 24 * 60);
        view.TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Asuncion");
        view.XAxis = new DateTimeAxis { IntervalType = ChartDateTimeIntervalType.Months, Interval = 1, LabelFormatter = static x => x.ToString("M/d HH:mm", CultureInfo.InvariantCulture) };

        // Act
        using var bitmap = view.Paint(1200, 240);

        // Assert
        Assert.Equal("9/1 00:00 10/1 01:00 11/1 00:00", String.Join(' ', view.ChartLayout.XAxis.Labels.Select(static x => x.Text)));
    }

    [Theory]
    [InlineData(ChartDateTimeIntervalType.Days, "11/2 11/3 11/4")]
    [InlineData(ChartDateTimeIntervalType.Hours, "11/2 12:00 11/3 00:00 12:00 11/4")]
    public void ARepeatedMidnightStartsTheDayOnce(ChartDateTimeIntervalType unit, string expected)
    {
        // Arrange
        using var view = Line(new DateTime(2024, 11, 2, 4, 0, 0, DateTimeKind.Utc), 2, 49 * 60);
        view.TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Havana");
        view.XAxis = new DateTimeAxis { IntervalType = unit, Interval = unit == ChartDateTimeIntervalType.Days ? 1 : 12 };

        // Act
        using var bitmap = view.Paint(1800, 240);

        // Assert
        var axis = view.ChartLayout.XAxis;
        Assert.Equal(expected, String.Join(' ', axis.Ticks.Select(x => axis.GetLabelText(x, []))));
    }

    [Fact]
    public void DailyValuesStayDatesWhereADayStartsAfterMidnight()
    {
        // Arrange
        var points = Enumerable.Range(4, 4).Select(static i => new ChartTimePoint(new DateTime(2026, 9, i), i)).ToList();
        using var heatmap = Heatmap(points);
        heatmap.TimeZone = Santiago;
        using var chart = Line(SpringInSantiago, 1, 1);
        chart.TimeZone = Santiago;
        chart.Series[0].ItemsSource = points;
        chart.XAxis = new DateTimeAxis { IntervalType = ChartDateTimeIntervalType.Days, Interval = 1 };
        chart.TrackballMode = ChartTrackballMode.Touch;

        // Act
        using var matrix = heatmap.Paint(400, 200);
        using var bitmap = chart.Paint(600, 240);
        var layout = chart.ChartLayout;
        chart.HandleTouch(1, SKTouchAction.Pressed, new Point(layout.XAxis.ToPixel(SpringInSantiago.Ticks), 100), 0);

        // Assert
        Assert.Equal(["09/04/2026", "09/05/2026", "09/06/2026", "09/07/2026"], heatmap.ChartLayout.ColumnNames);
        Assert.Equal("9/6", chart.TooltipHeader);
    }

    [Fact]
    public void HourlyColumnsNameTheFirstHourByItsDate()
    {
        // Arrange
        using var view = Heatmap([.. Enumerable.Range(0, 3).Select(static i => new ChartTimePoint(SpringInSantiago.AddHours(i), i))]);
        view.TimeZone = Santiago;

        // Act
        using var bitmap = view.Paint(400, 200);

        // Assert
        Assert.Equal(["9/6", "02:00", "03:00"], view.ChartLayout.ColumnLabels.Select(static x => x.Text));
    }

    [Fact]
    public void ASingleDayThatStartsAfterMidnightIsPaddedByDays()
    {
        // Arrange
        using var view = Line(SpringInSantiago, 1, 1);
        view.TimeZone = Santiago;

        // Act
        using var bitmap = view.Paint(600, 240);

        // Assert
        var scale = view.ChartLayout.XAxis.Scale;
        Assert.Equal((SpringInSantiago.AddDays(-1).Ticks, SpringInSantiago.AddDays(1).Ticks), (scale.Minimum, scale.Maximum));
    }

    private static IEnumerable<string> Segments(TestClamStateTimelineView view)
    {
        var layout = view.ChartLayout;
        return layout.Segments.Select((x, i) => $"{layout.GetText(i)} {StateTimelineLayout.FormatDuration((x.End ?? layout.RangeEnd) - x.Start)}");
    }

    private static TestClamChartView Line(DateTime start, int count, int minutes)
    {
        var view = new TestClamChartView { TimeZone = NewYork, Culture = CultureInfo.InvariantCulture, Density = ChartDensity.Full };
        view.Series.Add(new LineSeries { ItemsSource = Enumerable.Range(0, count).Select(i => new ChartTimePoint(start.AddMinutes(i * minutes), i)).ToList() });
        return view;
    }

    private static TestClamStateTimelineView Timeline(IEnumerable<TestStateItem> items) => new()
    {
        TimeZone = NewYork,
        Culture = CultureInfo.InvariantCulture,
        ValueAccessors = TestStateItem.Accessors,
        RowKey = "server",
        StartKey = "start",
        EndKey = "end",
        StateKey = "state",
        ItemsSource = items
    };

    private static TestClamHeatmapView Heatmap(IEnumerable<ChartTimePoint> items) => new() { TimeZone = NewYork, Culture = CultureInfo.InvariantCulture, Density = ChartDensity.Full, ItemsSource = items };
}
