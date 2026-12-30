namespace ClamChart.Tests.Rendering;

using SkiaSharp;

public sealed class ChartTooltipPainterTests
{
    private const string LongName = "A very long series name that does not fit in the view";

    [Fact]
    public void ValueStaysVisibleWhenTheNameDoesNotFit()
    {
        // Arrange
        // Act
        using var first = Draw("Time", ChartTooltipText.Create(LongName, "111"));
        using var second = Draw("Time", ChartTooltipText.Create(LongName, "888"));

        // Assert
        Assert.False(first.Bytes.AsSpan().SequenceEqual(second.Bytes));
        Assert.NotEqual(0, first.GetPixel(199, 20).Alpha);
    }

    [Theory]
    [InlineData(LongName)]
    [InlineData("A very long series name that does not fit in another view")]
    public void EllipsisReplacesTheEndOfTheName(string name)
    {
        // Arrange
        using var expected = Draw("Time", ChartTooltipText.Create(LongName, "10"));

        // Act
        using var actual = Draw("Time", ChartTooltipText.Create(name, "10"));

        // Assert
        Assert.True(expected.Bytes.AsSpan().SequenceEqual(actual.Bytes));
    }

    [Fact]
    public void TextWithoutANameAndTheHeaderAreShortenedAtTheEnd()
    {
        // Arrange
        // Act
        using var first = Draw(LongName + "1", new ChartTooltipText(LongName + "2"));
        using var second = Draw(LongName + "3", new ChartTooltipText(LongName + "4"));

        // Assert
        Assert.True(first.Bytes.AsSpan().SequenceEqual(second.Bytes));
    }

    private static SKBitmap Draw(string header, ChartTooltipText row)
    {
        var bitmap = new SKBitmap(200, 100);
        using var canvas = new SKCanvas(bitmap);
        using var text = new ChartTextPainter("sans-serif");
        using var paints = new PaintCache();
        canvas.Clear();
        ChartTooltipPainter.Draw(canvas, text, paints, header, [row], [SKColors.Red], new Point(100, 100), new ChartStyle(), 200, 100);
        return bitmap;
    }
}
