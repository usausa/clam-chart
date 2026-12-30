namespace ClamChart.Tests;

using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

[CollectionDefinition(nameof(ChartThemeTests), DisableParallelization = true)]
[Collection(nameof(ChartThemeTests))]
public sealed class ChartThemeTests
{
    [Theory]
    [InlineData(AppTheme.Light, "#C3C2B7", "#E1E0D9")]
    [InlineData(AppTheme.Dark, "#383835", "#2C2C2A")]
    public void TheThemeOfTheLibraryCarriesTheColorsOfBothThemes(AppTheme theme, string axisLine, string gridLine)
    {
        // Arrange
        var application = new Application { UserAppTheme = theme };
        try
        {
            application.Resources.MergedDictionaries.Add(new ClamChartThemes());
            using var view = new TestClamChartView();
            view.Style = (Style)application.Resources["ClamChartTheme"];

            // Act
            var style = view.EffectiveStyle;

            // Assert
            Assert.Equal(Color.FromArgb(axisLine), style.AxisLineColor);
            Assert.Equal(Color.FromArgb(gridLine), style.GridLineColor);
        }
        finally
        {
            Application.Current = null;
        }
    }
}
