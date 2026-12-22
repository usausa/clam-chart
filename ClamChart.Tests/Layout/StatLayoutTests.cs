namespace ClamChart.Tests.Layout;

public sealed class StatLayoutTests
{
    private const int Precision = 9;

    private static readonly StatDelta Up = new("+8.2%", 1, StatDeltaTone.Good);

    [Fact]
    public void AutoTurnsHorizontalAtTwoAndAHalfTimesTheHeight()
    {
        // Act
        var square = Layout(339, 136, new StatLayoutOptions { ValueText = "1" });
        var wide = Layout(340, 136, new StatLayoutOptions { ValueText = "1" });
        var forced = Layout(340, 136, new StatLayoutOptions { ValueText = "1", LayoutMode = ChartStatLayoutMode.Vertical });

        // Assert
        Assert.Equal(ChartStatLayoutMode.Vertical, square.Mode);
        Assert.Equal(ChartStatLayoutMode.Horizontal, wide.Mode);
        Assert.Equal(ChartStatLayoutMode.Vertical, forced.Mode);
    }

    [Fact]
    public void VerticalStacksTheTitleTheValueAndTheDelta()
    {
        // Act
        var layout = Layout(200, 200, new StatLayoutOptions { Title = "Sales", ValueText = "12.9M", Unit = "JPY", Delta = Up, Caption = "MoM" });

        // Assert
        Assert.Equal(ChartStatLayoutMode.Vertical, layout.Mode);
        Assert.Equal(new ChartRect(0, 0, 200, 14), layout.TitleBounds);
        Assert.Equal(32, layout.ValueFontSize);
        Assert.Equal(new ChartRect(0, 16, 80, 34), layout.ValueBounds);
        Assert.Equal(16, layout.UnitFontSize);
        Assert.Equal(4, layout.UnitGap);
        Assert.Equal(new ChartRect(84, 16, 24, 34), layout.UnitBounds);
        Assert.Equal(52, layout.ArrowBounds.Y);
        Assert.Equal(7.2, layout.ArrowBounds.Width, Precision);
        Assert.Equal(10.2, layout.DeltaBounds.X, Precision);
        Assert.Equal(30, layout.DeltaBounds.Width, Precision);
        Assert.Equal(46.2, layout.CaptionBounds.X, Precision);
        Assert.Equal(18, layout.CaptionBounds.Width, Precision);
        Assert.False(layout.HasTrend);
    }

    [Fact]
    public void BottomTrendFillsTheRestOfTheHeight()
    {
        // Act
        var layout = Layout(200, 200, new StatLayoutOptions { Title = "Sales", ValueText = "12.9M", Delta = Up, HasTrend = true });

        // Assert
        Assert.Equal(new ChartRect(0, 72, 200, 128), layout.TrendBounds);
    }

    [Fact]
    public void ValueShrinksToTheWidth()
    {
        // Act
        var layout = Layout(60, 200, new StatLayoutOptions { ValueText = "12.9M", Unit = "%" });

        // Assert
        Assert.Equal(20, layout.ValueFontSize);
        Assert.Equal(12, layout.UnitFontSize);
        Assert.True(layout.ValueBounds.Width + layout.UnitGap + layout.UnitBounds.Width <= 60);
    }

    [Fact]
    public void TrendGoesBeforeTheValueFallsBelowTheMinimum()
    {
        // Act
        var layout = Layout(200, 70, new StatLayoutOptions { Title = "Sales", ValueText = "12.9M", Delta = Up, HasTrend = true, LayoutMode = ChartStatLayoutMode.Vertical });

        // Assert
        Assert.False(layout.HasTrend);
        Assert.True(layout.Delta.IsVisible);
        Assert.Equal(32, layout.ValueFontSize);
    }

    [Fact]
    public void DeltaGoesNextAndThenTheUnit()
    {
        // Act
        var withoutDelta = Layout(200, 40, new StatLayoutOptions { Title = "Sales", ValueText = "12.9M", Delta = Up, Caption = "MoM", LayoutMode = ChartStatLayoutMode.Vertical });
        var withoutUnit = Layout(48, 200, new StatLayoutOptions { ValueText = "12.9M", Unit = "JPY" });

        // Assert
        Assert.False(withoutDelta.Delta.IsVisible);
        Assert.Null(withoutDelta.Caption);
        Assert.Equal(22, withoutDelta.ValueFontSize);
        Assert.Null(withoutUnit.Unit);
        Assert.Equal(19, withoutUnit.ValueFontSize);
    }

    [Fact]
    public void NarrowWidthDropsOnlyTheUnit()
    {
        // Act
        var layout = Layout(120, 200, new StatLayoutOptions { Title = "Users", ValueText = "1,454", Unit = "persons/day", Delta = Up, LayoutMode = ChartStatLayoutMode.Horizontal });

        // Assert
        Assert.Null(layout.Unit);
        Assert.True(layout.Delta.IsVisible);
        Assert.Equal(32, layout.ValueFontSize);
    }

    [Fact]
    public void ValueGoesBelowTheMinimumAndThenHides()
    {
        // Act
        var small = Layout(30, 200, new StatLayoutOptions { ValueText = "12.9M", Unit = "JPY" });
        var hidden = Layout(10, 200, new StatLayoutOptions { ValueText = "12.9M" });

        // Assert
        Assert.Equal(12, small.ValueFontSize);
        Assert.Null(small.Unit);
        Assert.Null(hidden.ValueText);
        Assert.Equal(0, hidden.ValueFontSize);
    }

    [Fact]
    public void HorizontalPutsTheValueAtTheTopRight()
    {
        // Act
        var layout = Layout(400, 100, new StatLayoutOptions { Title = "CPU", ValueText = "42.5", Unit = "%", Delta = Up, Caption = "1h", HasTrend = true });

        // Assert
        Assert.Equal(ChartStatLayoutMode.Horizontal, layout.Mode);
        Assert.Equal(32, layout.ValueFontSize);
        Assert.Equal(new ChartRect(400 - 8, 0, 8, 34), layout.UnitBounds);
        Assert.Equal(400 - 8 - 4 - 64, layout.ValueBounds.X, Precision);
        Assert.Equal(0, layout.TitleBounds.X);
        Assert.Equal(400 - 8 - 4 - 64 - 8, layout.TitleBounds.Width, Precision);
        Assert.Equal(400, layout.CaptionBounds.Right, Precision);
        Assert.Equal(36, layout.DeltaBounds.Y, Precision);
        Assert.Equal(new ChartRect(0, 56, 400, 44), layout.TrendBounds);
    }

    [Fact]
    public void HorizontalKeepsRoomForTheTitle()
    {
        // Act
        var layout = Layout(200, 60, new StatLayoutOptions { Title = "Requests per second", ValueText = "12,345,678" });

        // Assert
        Assert.True(layout.ValueBounds.Width <= (200 * (1 - StatLayout.TitleShare)) - StatLayout.ValueGap);
        Assert.True(layout.TitleBounds.Width >= 200 * StatLayout.TitleShare);
    }

    [Fact]
    public void RightPutsTheDeltaAtTheEndOfTheRowOfTheValue()
    {
        // Act
        var layout = Layout(240, 200, new StatLayoutOptions { Title = "Sales", ValueText = "12.9M", Unit = "JPY", Delta = Up, Caption = "MoM", DeltaPlacement = ChartDeltaPlacement.Right, HasTrend = true });

        // Assert
        Assert.Equal(new ChartRect(0, 16, 80, 34), layout.ValueBounds);
        Assert.Equal(new ChartRect(84, 16, 24, 34), layout.UnitBounds);
        Assert.False(layout.IsValueRightAligned);
        Assert.Equal(240 - 64.2, layout.ArrowBounds.X, Precision);
        Assert.Equal(240 - 54, layout.DeltaBounds.X, Precision);
        Assert.Equal(240, layout.CaptionBounds.Right, Precision);
        Assert.Equal(layout.ValueBounds.CenterY, layout.ArrowBounds.CenterY, Precision);
        Assert.Equal(layout.ValueBounds.CenterY, layout.DeltaBounds.CenterY, Precision);
        Assert.Equal(layout.ValueBounds.CenterY, layout.CaptionBounds.CenterY, Precision);
        Assert.Equal(240 - 64.2 - StatLayout.ValueGap - 28, layout.ValueMaxWidth, Precision);
        Assert.Equal(new ChartRect(0, 56, 240, 144), layout.TrendBounds);
    }

    [Fact]
    public void RightPutsTheValueInTheMiddleOfAHorizontalTile()
    {
        // Act
        var layout = Layout(400, 100, new StatLayoutOptions { Title = "CPU", ValueText = "42.5", Unit = "%", Delta = Up, Caption = "1h", DeltaPlacement = ChartDeltaPlacement.Right, HasTrend = true });

        // Assert
        Assert.Equal(ChartStatLayoutMode.Horizontal, layout.Mode);
        Assert.Equal(0, layout.ValueBounds.Y);
        Assert.Equal(layout.ValueBounds.X - 18, layout.ArrowBounds.X - layout.UnitBounds.Right, Precision);
        Assert.Equal(layout.ValueBounds.X - StatLayout.ValueGap, layout.TitleBounds.Right, Precision);
        Assert.Equal(400, layout.CaptionBounds.Right, Precision);
        Assert.Equal(layout.ValueBounds.CenterY, layout.DeltaBounds.CenterY, Precision);
        Assert.True(layout.IsValueRightAligned);
        Assert.Equal(layout.ValueBounds.Right - 18 - StatLayout.ValueGap, layout.ValueMaxWidth, Precision);
        Assert.Equal(new ChartRect(0, 40, 400, 60), layout.TrendBounds);
    }

    [Fact]
    public void RightWithoutATitleKeepsTheValueAtTheLeft()
    {
        // Act
        var layout = Layout(400, 100, new StatLayoutOptions { ValueText = "42.5", Delta = Up, DeltaPlacement = ChartDeltaPlacement.Right });
        var narrow = Layout(60, 20, new StatLayoutOptions { ValueText = "42.5", Delta = Up, DeltaPlacement = ChartDeltaPlacement.Right });

        // Assert
        Assert.Equal(ChartStatLayoutMode.Horizontal, layout.Mode);
        Assert.Equal(0, layout.ValueBounds.X);
        Assert.False(layout.IsValueRightAligned);
        Assert.Equal(400, layout.DeltaBounds.Right, Precision);
        Assert.Equal(ChartStatLayoutMode.Horizontal, narrow.Mode);
        Assert.False(narrow.Delta.IsVisible);
        Assert.Equal(0, narrow.ValueBounds.X);
    }

    [Fact]
    public void RightLeavesTheRestOfTheRowToALongTitle()
    {
        // Act
        var layout = Layout(400, 100, new StatLayoutOptions { Title = new string('A', 60), ValueText = "42.5", Delta = Up, DeltaPlacement = ChartDeltaPlacement.Right });

        // Assert
        Assert.Equal(layout.ArrowBounds.X - StatLayout.ValueGap, layout.ValueBounds.Right, Precision);
        Assert.Equal(layout.ValueBounds.X - StatLayout.ValueGap, layout.TitleBounds.Right, Precision);
        Assert.True(layout.TitleBounds.Width > 400 * StatLayout.TitleShare);
    }

    [Theory]
    [InlineData(160, 120, ChartStatLayoutMode.Vertical, ChartDeltaPlacement.Bottom)]
    [InlineData(400, 100, ChartStatLayoutMode.Horizontal, ChartDeltaPlacement.Right)]
    public void AutoPlacementFollowsTheArrangement(double width, double height, ChartStatLayoutMode mode, ChartDeltaPlacement placement)
    {
        // Arrange
        var options = new StatLayoutOptions { Title = "Sales", ValueText = "12.9M", Unit = "JPY", Delta = Up, Caption = "MoM", HasTrend = true };

        // Act
        var automatic = Layout(width, height, options with { DeltaPlacement = ChartDeltaPlacement.Auto });
        var expected = Layout(width, height, options with { DeltaPlacement = placement });

        // Assert
        Assert.Equal(mode, automatic.Mode);
        Assert.Equal(expected.ValueBounds, automatic.ValueBounds);
        Assert.Equal(expected.DeltaBounds, automatic.DeltaBounds);
        Assert.Equal(expected.TrendBounds, automatic.TrendBounds);
    }

    [Theory]
    [InlineData(134, true, true, true)]
    [InlineData(133, false, true, true)]
    [InlineData(110, false, true, true)]
    [InlineData(109, false, false, true)]
    [InlineData(61, false, false, true)]
    [InlineData(60, false, false, false)]
    public void ANarrowRowDropsTheCaptionThenTheDeltaAndThenTheUnit(double width, bool caption, bool delta, bool unit)
    {
        // Act
        var layout = Layout(width, 200, new StatLayoutOptions { Title = "Sales", ValueText = "12.9M", Unit = "JPY", Delta = Up, Caption = "MoM", DeltaPlacement = ChartDeltaPlacement.Right });

        // Assert
        Assert.Equal(caption, layout.Caption is not null);
        Assert.Equal(delta, layout.Delta.IsVisible);
        Assert.Equal(unit, layout.Unit is not null);
        Assert.True(layout.ValueFontSize >= 16);
        Assert.True((delta ? layout.ArrowBounds.X - StatLayout.ValueGap : width) >= Math.Max(layout.ValueBounds.Right, layout.UnitBounds.Right));
    }

    [Theory]
    [InlineData(56, true, true, 16)]
    [InlineData(55, false, true, 32)]
    [InlineData(40, false, true, 22)]
    [InlineData(30, false, true, 12)]
    [InlineData(29, false, false, 11)]
    public void AShortRowDropsTheTrendAndThenTheDeltaThatDoesNotFit(double height, bool trend, bool delta, double size)
    {
        // Act
        var layout = Layout(200, height, new StatLayoutOptions { Title = "Sales", ValueText = "12.9M", Delta = Up, DeltaPlacement = ChartDeltaPlacement.Right, LayoutMode = ChartStatLayoutMode.Vertical, HasTrend = true });

        // Assert
        Assert.Equal(trend, layout.HasTrend);
        Assert.Equal(delta, layout.Delta.IsVisible);
        Assert.Equal(size, layout.ValueFontSize);
    }

    [Fact]
    public void AValueSmallerThanTheDeltaIsCenteredInTheRow()
    {
        // Arrange
        var options = new StatLayoutOptions { Title = "Sales", ValueText = "12.9M", ValueFontSize = 8, Delta = Up, DeltaPlacement = ChartDeltaPlacement.Right, LayoutMode = ChartStatLayoutMode.Vertical, HasTrend = true };

        // Act
        var layout = Layout(200, 52, options);
        var shorter = Layout(200, 51, options);

        // Assert
        Assert.Equal(new ChartRect(0, 18, 20, 10), layout.ValueBounds);
        Assert.Equal(16, layout.DeltaBounds.Y);
        Assert.True(layout.HasTrend);
        Assert.False(shorter.HasTrend);
        Assert.True(shorter.Delta.IsVisible);
    }

    [Fact]
    public void RightTrendTakesFortyPercentOfTheWidth()
    {
        // Act
        var layout = Layout(200, 100, new StatLayoutOptions { ValueText = "12.9M", HasTrend = true, TrendPlacement = ChartTrendPlacement.Right }, new Thickness(10));

        // Assert
        Assert.Equal(new ChartRect(118, 10, 72, 80), layout.TrendBounds);
        Assert.True(layout.ValueBounds.Right <= 118 - StatLayout.TrendGap);
    }

    [Fact]
    public void BackgroundTrendCoversTheBottomEdgeToEdge()
    {
        // Act
        var layout = Layout(200, 100, new StatLayoutOptions { ValueText = "12.9M", HasTrend = true, TrendPlacement = ChartTrendPlacement.Background }, new Thickness(10));

        // Assert
        Assert.Equal(new ChartRect(0, 40, 200, 60), layout.TrendBounds);
        Assert.Equal(32, layout.ValueFontSize);
    }

    [Fact]
    public void CaptionIsShortenedOrDropped()
    {
        // Act
        var shortened = Layout(80, 200, new StatLayoutOptions { ValueText = "1", Delta = Up, Caption = "Previous month" });
        var dropped = Layout(52, 200, new StatLayoutOptions { ValueText = "1", Delta = Up, Caption = "Previous month" });
        var hidden = Layout(20, 200, new StatLayoutOptions { ValueText = "1", Delta = Up });

        // Assert
        Assert.Equal(80, shortened.CaptionBounds.Right, Precision);
        Assert.Null(dropped.Caption);
        Assert.True(dropped.Delta.IsVisible);
        Assert.False(hidden.Delta.IsVisible);
    }

    [Fact]
    public void IconSitsBeforeTheTitleAndTheBandAtTheLeftEdge()
    {
        // Act
        var layout = Layout(200, 120, new StatLayoutOptions { Title = "Errors", ValueText = "3", IconLevel = ChartThresholdLevel.Critical, ShowBand = true }, new Thickness(12));

        // Assert
        Assert.Equal(new ChartRect(12, 12, 12, 14), layout.IconBounds);
        Assert.Equal(28, layout.TitleBounds.X);
        Assert.Equal(new ChartRect(0, 0, 4, 120), layout.BandBounds);
    }

    [Fact]
    public void MissingValueKeepsTheTitle()
    {
        // Act
        var layout = Layout(200, 120, new StatLayoutOptions { Title = "Sales", Unit = "JPY" });

        // Assert
        Assert.Null(layout.ValueText);
        Assert.Null(layout.Unit);
        Assert.Equal(new ChartRect(0, 0, 200, 14), layout.TitleBounds);
    }

    private static StatLayout Layout(double width, double height, StatLayoutOptions options, Thickness padding = default)
    {
        var layout = new StatLayout();
        layout.Update(width, height, padding, ChartStyles.Light, options, new TestTextMeasurer());
        return layout;
    }
}
