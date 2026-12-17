namespace ClamChart.Tests.Rendering;

public sealed class ChartCultureTests
{
    [Theory]
    [InlineData("", false)]
    [InlineData("ja-JP", false)]
    [InlineData("en-US", false)]
    [InlineData("zh-CN", false)]
    [InlineData("en-GB", true)]
    [InlineData("de-DE", true)]
    [InlineData("fr-FR", true)]
    public void DayFirstFollowsTheShortDateOfTheCulture(string name, bool expected)
    {
        // Act & Assert
        Assert.Equal(expected, ChartCulture.IsDayFirst(CultureInfo.GetCultureInfo(name)));
    }

    [Theory]
    [InlineData("'day' M/d/yyyy", false)]
    [InlineData("\"Month\" d/M/yyyy", true)]
    [InlineData("\\d M/d/yyyy", false)]
    [InlineData("yyyy", false)]
    public void DayFirstSkipsQuotedAndEscapedLetters(string pattern, bool expected)
    {
        // Arrange
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.DateTimeFormat.ShortDatePattern = pattern;

        // Act & Assert
        Assert.Equal(expected, ChartCulture.IsDayFirst(culture));
    }
}
