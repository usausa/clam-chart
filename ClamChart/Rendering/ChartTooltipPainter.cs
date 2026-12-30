namespace ClamChart.Rendering;

using ClamChart.Layout;

using SkiaSharp;
using SkiaSharp.Views.Maui;

internal static class ChartTooltipPainter
{
    private const float Padding = 8;

    private const float RowGap = 2;

    private const float MarkerGap = 6;

    private const float Clearance = 48;

    public static void Draw(SKCanvas canvas, ChartTextPainter text, PaintCache paints, string header, IReadOnlyList<ChartTooltipText> texts, IReadOnlyList<SKColor> colors, Point finger, ChartStyle style, float width, float height)
    {
        var size = style.TooltipFontSize;
        var lineHeight = (float)text.GetLineHeight(size);
        var marker = (float)style.LegendMarkerSize;
        var rows = 1;
        var content = (float)text.Measure(header, size, Double.PositiveInfinity);
        for (var s = 0; (s < texts.Count) && (s < colors.Count); s++)
        {
            if (texts[s].Text is { } row)
            {
                rows++;
                content = Math.Max(content, marker + MarkerGap + (float)text.Measure(row, size, Double.PositiveInfinity));
            }
        }

        var limit = Math.Max(0, width - (Padding * 2));
        var headerWidth = content > limit ? limit : Double.PositiveInfinity;
        content = Math.Min(content, limit);
        var boxWidth = content + (Padding * 2);
        var boxHeight = (rows * lineHeight) + ((rows - 1) * RowGap) + (Padding * 2);
        var left = boxWidth < width ? Math.Clamp((float)finger.X - (boxWidth / 2), 0, width - boxWidth) : 0;
        var top = (float)finger.Y - Clearance - boxHeight;
        if (top < 0)
        {
            top = (float)finger.Y + Clearance;
        }

        if (top + boxHeight > height)
        {
            top = Math.Max(0, height - boxHeight);
        }

        var box = SKRect.Create(left, top, boxWidth, boxHeight);
        var corner = (float)style.TooltipCornerRadius;
        canvas.DrawRoundRect(box, corner, corner, paints.Fill(style.TooltipBackground.ToSKColor()));
        canvas.DrawRoundRect(box, corner, corner, paints.Stroke(style.TooltipBorderColor.ToSKColor(), 0, SKStrokeCap.Butt));
        var color = style.TooltipTextColor.ToSKColor();
        var x = left + Padding;
        var y = top + Padding;
        text.DrawText(canvas, header, new ChartRect(x, y, content, lineHeight), size, headerWidth, color, style, false);
        for (var s = 0; (s < texts.Count) && (s < colors.Count); s++)
        {
            if (texts[s].Text is not { } row)
            {
                continue;
            }

            y += lineHeight + RowGap;
            canvas.DrawCircle(x + (marker / 2), y + (lineHeight / 2), marker / 2, paints.Fill(colors[s]));
            var bounds = new ChartRect(x + marker + MarkerGap, y, content - marker - MarkerGap, lineHeight);
            var rowWidth = text.Measure(row, size, Double.PositiveInfinity);
            var rowLimit = Math.Max(0, limit - marker - MarkerGap);
            if (rowWidth <= rowLimit)
            {
                text.DrawText(canvas, row, bounds, size, Double.PositiveInfinity, color, style, false);
            }
            else
            {
                DrawShortened(canvas, text, texts[s], bounds, rowWidth, rowLimit, color, style);
            }
        }
    }

    private static void DrawShortened(SKCanvas canvas, ChartTextPainter text, ChartTooltipText row, ChartRect bounds, double rowWidth, double limit, SKColor color, ChartStyle style)
    {
        var size = style.TooltipFontSize;
        if ((row.Name is not { } name) || (row.Value is not { } value))
        {
            text.DrawText(canvas, row.Text!, bounds, size, limit, color, style, false);
            return;
        }

        var valueWidth = text.Measure(value, size, Double.PositiveInfinity);
        var gap = rowWidth - text.Measure(name, size, Double.PositiveInfinity) - valueWidth;
        var nameWidth = limit - valueWidth - gap;
        if (nameWidth > 0)
        {
            text.DrawText(canvas, name, bounds, size, nameWidth, color, style, false);
            bounds = bounds with { X = bounds.X + text.Measure(name, size, nameWidth) + gap };
        }

        text.DrawText(canvas, value, bounds, size, limit, color, style, false);
    }
}
