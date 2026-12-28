namespace ClamChart.Tests.Data;

public sealed class SelectionPointsTests
{
    [Fact]
    public void ItemThatHasNotArrivedIsNotCompared()
    {
        // Arrange
        var tracker = new SelectionTracker();
        tracker.Set([new ChartSelection(null, "Late")], true);
        tracker.Add(null, "Item", null, new SelectionPoint(0, 1), true);
        var points = new SelectionPoints();

        // Act
        points.Fill(tracker, false, 1);

        // Assert
        Assert.Equal([1], points.GetIndexes());
        Assert.True(points.Matches(tracker, false));
    }
}
