namespace ClamChart.Tests;

using SkiaSharp;

internal static class TestChartPixels
{
    private const float Scale = 2;

    public static SKColor GetPixel(SKBitmap bitmap, double x, double y) =>
        bitmap.GetPixel((int)Math.Round(x * Scale), (int)Math.Round(y * Scale));

    public static int GetAlpha(SKBitmap bitmap, double x, double y) => GetPixel(bitmap, x, y).Alpha;

    public static int CountPixels(SKBitmap bitmap, double x, double y, double width, double height, Func<SKColor, bool> predicate)
    {
        var count = 0;
        for (var row = Math.Max(0, (int)(y * Scale)); row < Math.Min(bitmap.Height, (y + height) * Scale); row++)
        {
            for (var column = Math.Max(0, (int)(x * Scale)); column < Math.Min(bitmap.Width, (x + width) * Scale); column++)
            {
                count += predicate(bitmap.GetPixel(column, row)) ? 1 : 0;
            }
        }

        return count;
    }

    public static long MeasurePaint(ChartViewBase view)
    {
        using var bitmap = new SKBitmap(720, 480);
        using var canvas = new SKCanvas(bitmap);
        return MeasureRender(view, canvas);
    }

    private static long MeasureRender(ChartViewBase view, SKCanvas canvas) => ChartAllocation.Measure(() => view.Render(canvas, 360, 240));
}
