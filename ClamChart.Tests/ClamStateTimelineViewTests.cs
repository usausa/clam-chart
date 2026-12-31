namespace ClamChart.Tests;

using ClamChart.Tests.Data;

public sealed class ClamStateTimelineViewTests
{
    private static readonly DateTime Origin = new(2026, 10, 22, 0, 0, 0);

    [Fact]
    public void DefaultsFollowGrafana()
    {
        // Arrange
        using var view = new TestClamStateTimelineView();

        // Assert
        Assert.True(view.MergeValues);
        Assert.Equal(ChartVisibilityMode.Auto, view.ShowValue);
        Assert.Equal(ChartValueAlignment.Left, view.AlignValue);
        Assert.Equal(0.9, view.RowHeight);
        Assert.Equal(0.7, view.FillOpacity);
        Assert.Equal(0, view.LineWidth);
        Assert.Equal(ChartLegendPosition.Bottom, view.LegendPosition);
        Assert.Equal(ChartTrackballMode.None, view.TrackballMode);
        Assert.Empty(view.ValueMappings);
        Assert.Empty(view.Thresholds);
    }

    [Fact]
    public void InvalidValuesAreRejected()
    {
        // Arrange
        using var view = new TestClamStateTimelineView();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => view.RowHeight = 1.1);
        Assert.Throws<ArgumentOutOfRangeException>(() => view.RowHeight = Double.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => view.FillOpacity = -0.1);
        Assert.Throws<ArgumentOutOfRangeException>(() => view.LineWidth = -1);
        Assert.Throws<ArgumentNullException>(() => view.ValueMappings = null!);
        Assert.Throws<ArgumentNullException>(() => view.Thresholds = null!);
    }

    [Fact]
    public void ItemsAreReadWithTheKeys()
    {
        // Arrange
        using var view = Servers();

        // Act
        using var bitmap = view.Paint(300, 200);

        // Assert
        var layout = view.ChartLayout;
        Assert.Equal(["web", "db"], layout.RowNames);
        Assert.Equal(["Running", "Stopped", "Running", "Running"], Enumerable.Range(0, 4).Select(layout.GetText));
        Assert.Equal(4, view.RenderedPointCount);
    }

    [Fact]
    public void MappingChangesAreFollowed()
    {
        // Arrange
        using var view = Servers();
        view.OnAttached();
        using var first = view.Paint(300, 200);

        // Act
        view.ValueMappings.Add(new ChartValueMapping { Value = "Stopped", Text = "Down", Level = ChartThresholdLevel.Critical });
        using var second = view.Paint(300, 200);

        // Assert
        Assert.Equal("Down", view.ChartLayout.GetText(1));
    }

    [Fact]
    public void MissingKeysAreReportedOnce()
    {
        // Arrange
        using var capture = new TraceCapture();
        using var view = new TestClamStateTimelineView();
        view.ValueAccessors = TestStateItem.Accessors;
        view.StartKey = "start";
        view.ItemsSource = Items();
        var message = "The state timeline needs StartKey and StateKey.";
        var before = capture.Count(message);

        // Act
        using var first = view.Paint(300, 200);
        view.ItemsSource = Items();
        using var second = view.Paint(300, 200);

        // Assert
        Assert.Equal(before + 1, capture.Count(message));
        Assert.Equal(0, view.RenderedPointCount);
    }

    [Fact]
    public void SummaryNamesTheLastStateOfEachRow()
    {
        // Arrange
        using var view = Servers();
        view.Culture = CultureInfo.InvariantCulture;

        // Act
        using var bitmap = view.Paint(300, 200);

        // Assert
        Assert.Equal("web: last Running; db: last Running", SemanticProperties.GetDescription(view));
    }

    [Theory]
    [InlineData("ar-SA")]
    [InlineData("fa-IR")]
    [InlineData("th-TH")]
    public void TimeLabelsUseTheGregorianCalendarOfTheCulture(string name)
    {
        // Arrange
        var culture = CultureInfo.GetCultureInfo(name);
        var gregorian = (CultureInfo)culture.Clone();
        gregorian.DateTimeFormat.Calendar = new GregorianCalendar();
        var start = new DateTime(2076, 6, 1);
        using var view = Servers();
        view.Culture = culture;
        view.ItemsSource = new List<TestStateItem>
        {
            new("web", start, "Running"),
            new("web", start.AddYears(1), "Stopped"),
            new("web", start.AddYears(2), "Running", start.AddYears(2).AddMonths(6))
        };

        // Act
        using var bitmap = view.Paint(360, 200);

        // Assert
        var axis = view.ChartLayout.Axis;
        Assert.Equal(TimeLabelPrecision.Month, axis.TimeInterval.LabelPrecision);
        Assert.NotEmpty(axis.Labels);
        Assert.All(axis.Labels, x => Assert.Equal(ChartDateTime.FromTicks(x.Value).ToString(axis.TimeInterval.GetTickFormat(x.Value, ChartClock.Utc, ChartCulture.IsDayFirst(gregorian)), gregorian), x.Text));
    }

    [Fact]
    public void ANullEndLastsUntilTheNextStartAndANullStartIsLeftOut()
    {
        // Arrange
        using var view = Servers();
        view.ValueAccessors = new ChartAccessorCollection<Span>
        {
            { "server", static _ => "web" },
            { "start", static x => x.Start },
            { "end", static x => x.End },
            { "state", static x => x.State }
        };
        view.ItemsSource = new List<Span> { new(Origin, Origin.AddHours(1), "Running"), new(null, null, "Lost"), new(Origin.AddHours(2), null, "Stopped"), new(Origin.AddHours(5), null, "Running") };

        // Act
        using var bitmap = view.Paint(360, 200);

        // Assert
        Assert.Equal(
            [(0, Origin.Ticks, Origin.AddHours(1).Ticks), (2, Origin.AddHours(2).Ticks, Origin.AddHours(5).Ticks), (3, Origin.AddHours(5).Ticks, null)],
            view.ChartLayout.Segments.Select(static x => (x.DataIndex, (long)x.Start, (long?)x.End)));
    }

    private static List<TestStateItem> Items() =>
    [
        new("web", Origin, "Running"),
        new("web", Origin.AddHours(2), "Stopped"),
        new("db", Origin, "Running"),
        new("web", Origin.AddHours(3), "Running")
    ];

    private static TestClamStateTimelineView Servers() =>
        new()
        {
            TimeZone = TimeZoneInfo.Utc,
            ValueAccessors = TestStateItem.Accessors,
            RowKey = "server",
            StartKey = "start",
            EndKey = "end",
            StateKey = "state",
            ItemsSource = Items()
        };

    private sealed record Span(DateTime? Start, DateTime? End, string State);
}
