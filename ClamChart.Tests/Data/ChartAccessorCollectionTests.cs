namespace ClamChart.Tests.Data;

public sealed class ChartAccessorCollectionTests
{
    [Fact]
    public void AccessorsAreRegisteredByKeyWithTheirValueType()
    {
        // Arrange
        IChartAccessorProvider provider = TestSalesItem.Accessors;
        string[] keys = ["month", "sales", "target", "count", "date", "time", "color"];

        // Act & Assert
        Assert.Equal(7, TestSalesItem.Accessors.Count);
        Assert.Equal(keys, TestSalesItem.Accessors);
        Assert.True(TestSalesItem.Accessors.ContainsKey("sales"));
        Assert.Equal(typeof(TestSalesItem), provider.FindAccessor("sales")!.ItemType);
        Assert.Equal(typeof(double), provider.FindAccessor("sales")!.ValueType);
        Assert.Equal(typeof(double?), provider.FindAccessor("target")!.ValueType);
        Assert.Equal(typeof(double), provider.FindAccessor("count")!.ValueType);
        Assert.Equal(ChartValueKind.Time, provider.FindAccessor("date")!.Kind);
        Assert.Equal(ChartValueKind.Time, provider.FindAccessor("time")!.Kind);
        Assert.Equal(ChartValueKind.Text, provider.FindAccessor("month")!.Kind);
        Assert.Equal(ChartValueKind.Color, provider.FindAccessor("color")!.Kind);
        Assert.Null(provider.FindAccessor("unknown"));
    }

    [Fact]
    public void ANullDateIsAMissingValue()
    {
        // Arrange
        var date = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var accessors = new ChartAccessorCollection<Stamp>
        {
            { "date", static x => x.Date },
            { "time", static x => x.Time }
        };
        IChartAccessorProvider provider = accessors;

        // Act & Assert
        foreach (var (key, type) in new[] { ("date", typeof(DateTime?)), ("time", typeof(DateTimeOffset?)) })
        {
            var accessor = provider.FindAccessor(key)!;
            Assert.Equal(ChartValueKind.Time, accessor.Kind);
            Assert.Equal(typeof(Stamp), accessor.ItemType);
            Assert.Equal(type, accessor.ValueType);
            Assert.Equal(date.Ticks, accessor.GetTicks(new Stamp(date, new DateTimeOffset(date)), ChartClock.Utc));
            Assert.Equal(date.Ticks, accessor.GetTime(new Stamp(date, new DateTimeOffset(date)), ChartClock.Utc));
            Assert.Null(accessor.GetTicks(new Stamp(null, null), ChartClock.Utc));
            Assert.Equal(Double.NaN, accessor.GetTime(new Stamp(null, null), ChartClock.Utc));
            Assert.Equal(Double.NaN, accessor.GetTime(null, ChartClock.Utc));
        }
    }

    [Fact]
    public void DuplicateKeysAreRejected()
    {
        // Arrange
        var accessors = new ChartAccessorCollection<TestSalesItem>
        {
            { "sales", static x => x.Sales }
        };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => accessors.Add("sales", static x => x.Target));
    }

    private sealed record Stamp(DateTime? Date, DateTimeOffset? Time);
}
