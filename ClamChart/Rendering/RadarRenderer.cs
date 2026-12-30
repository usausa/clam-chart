namespace ClamChart.Rendering;

using ClamChart.Animation;
using ClamChart.Data;
using ClamChart.Layout;

using SkiaSharp;
using SkiaSharp.Views.Maui;

internal sealed class RadarRenderer : IDisposable
{
    private const float VertexMarkerSize = 8;

    private const double Tolerance = 1e-9;

    private const float SelectedMarkerStart = 0.6f;

    private readonly PaintCache paints = new();
    private readonly ChartTextPainter text;
    private readonly List<SKPath?> paths = [];
    private readonly List<SKPath?> areas = [];
    private readonly List<(int Series, int Axis)> isolated = [];
    private readonly List<int> selectedAxes = [];
    private readonly List<int> previousAxes = [];
    private SKPath? gridPath;
    private SKPath? revealPath;
    private int layoutVersion = -1;
    private int displayVersion = -1;

    public IChartTextMeasurer Measurer => text;

    public RadarRenderer(string fontFamily)
    {
        text = new ChartTextPainter(fontFamily);
    }

    public void Dispose()
    {
        paints.Dispose();
        text.Dispose();
        ReleasePaths();
    }

    public void DrawEmptyText(SKCanvas canvas, string value, ChartRect bounds, ChartStyle style) => text.DrawEmptyText(canvas, value, bounds, style);

    public void Render(SKCanvas canvas, RadarLayout layout, RadarInterpolator display, IReadOnlyList<RadarSeries> series, IReadOnlyList<SKColor> colors, RadarInteraction interaction, ChartStyle style, float width, float height)
    {
        EnsurePaths(layout, display, series);
        var progress = interaction.SelectionProgress < 1 ? display.Ease(interaction.SelectionProgress) : 1;
        var current = GetSelectedSeries(series, interaction.Selected);
        var previous = progress < 1 ? GetSelectedSeries(series, interaction.Previous) : null;
        FindAxes(layout, interaction.Selected, selectedAxes);
        previousAxes.Clear();
        if (progress < 1)
        {
            FindAxes(layout, interaction.Previous, previousAxes);
        }
        DrawGrid(canvas, style);
        ClearLevels(canvas, layout, display);
        DrawAxisLabels(canvas, layout, interaction.Selected.IsCategory, style);
        DrawSeries(canvas, layout, display, series, colors, new RadarSelection(previous, current, progress, style.DimmedOpacity), style);
        DrawLevels(canvas, layout, display, style);
        DrawTrackedAxis(canvas, layout, interaction, style);
        DrawMarkers(canvas, layout, display, series, colors, interaction, (float)progress, style);
        DrawLegend(canvas, layout, series, colors, style);
        DrawTooltip(canvas, colors, interaction, style, width, height);
    }

    private static SelectionPoints? GetSelectedSeries(IReadOnlyList<RadarSeries> series, SelectionPoints points)
    {
        if (points.IsCategory)
        {
            return null;
        }

        for (var i = 0; i < points.Count; i++)
        {
            if ((points[i].Series < series.Count) && series[points[i].Series].IsVisible)
            {
                return points;
            }
        }

        return null;
    }

    private static void FindAxes(RadarLayout layout, SelectionPoints points, List<int> axes)
    {
        axes.Clear();
        for (var i = 0; i < points.Count; i++)
        {
            axes.Add(points[i].Series < layout.SeriesCount ? layout.FindAxis(points[i].Series, points[i].Index) : -1);
        }
    }

    private static bool TryGetLevelBounds(RadarLayout layout, RadarInterpolator display, RadarLevel level, out ChartRect bounds)
    {
        var scale = display.Scale;
        var ratio = scale.Span > 0 ? (level.Value - scale.Minimum) / scale.Span : 0;
        if ((ratio <= Tolerance) || (ratio > 1 + Tolerance))
        {
            bounds = default;
            return false;
        }

        var height = layout.LabelHeight;
        bounds = new ChartRect(layout.CenterX - (level.Width / 2), layout.CenterY - (layout.Radius * ratio) - (height / 2), level.Width, height);
        return true;
    }

    private static double GetRingRatio(double value, AxisScale scale)
    {
        var ratio = scale.Span > 0 ? (value - scale.Minimum) / scale.Span : 0;
        return (ratio > Tolerance) && (ratio < 1 - Tolerance) ? ratio : 0;
    }

    private void EnsurePaths(RadarLayout layout, RadarInterpolator display, IReadOnlyList<RadarSeries> series)
    {
        var count = series.Count;
        if ((layout.Version == layoutVersion) && (display.Version == displayVersion) && (paths.Count == count))
        {
            return;
        }

        ReleasePaths();
        layoutVersion = layout.Version;
        displayVersion = display.Version;
        if (layout.Radius <= 0)
        {
            for (var s = 0; s < count; s++)
            {
                paths.Add(null);
                areas.Add(null);
            }

            return;
        }

        gridPath = BuildGrid(layout, display);
        for (var s = 0; s < count; s++)
        {
            var cut = !series[s].ConnectNulls && HasGap(layout, display, s);
            paths.Add(cut ? BuildRuns(layout, display, s, false) : BuildSeries(layout, display, s));
            areas.Add(cut ? BuildRuns(layout, display, s, true) : null);
            if (cut)
            {
                FindIsolated(layout, display, s);
            }
        }

        if (display.RevealAngle < 360)
        {
            revealPath = BuildReveal(layout, display.RevealAngle);
        }
    }

    private static bool HasGap(RadarLayout layout, RadarInterpolator display, int seriesIndex)
    {
        for (var k = 0; k < layout.AxisCount; k++)
        {
            if (!HasVertex(display, seriesIndex, k))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasVertex(RadarInterpolator display, int seriesIndex, int axis) => Double.IsFinite(display.GetValue(seriesIndex, axis));

    private static (double X, double Y) GetVertex(RadarLayout layout, RadarInterpolator display, int seriesIndex, int axis) =>
        layout.GetPoint(axis, RadarLayout.GetRatio(display.GetValue(seriesIndex, axis), display.Scale) * display.Growth);

    private SKPath BuildGrid(RadarLayout layout, RadarInterpolator display)
    {
        var builder = paints.Path;
        var ticks = layout.Ticks;
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < ticks.Count; i++)
        {
            var ratio = GetRingRatio(ticks[i], display.Scale);
            if (ratio > 0)
            {
                AddRing(builder, layout, layout.Radius * ratio);
            }
        }

        AddRing(builder, layout, layout.Radius);
        var x = (float)layout.CenterX;
        var y = (float)layout.CenterY;
        for (var k = 0; k < layout.AxisCount; k++)
        {
            var (endX, endY) = layout.GetPoint(k, 1);
            builder.MoveTo(x, y);
            builder.LineTo((float)endX, (float)endY);
        }

        return builder.Detach();
    }

    private static void AddRing(SKPathBuilder builder, RadarLayout layout, double radius)
    {
        if (layout.IsCircle)
        {
            builder.AddCircle((float)layout.CenterX, (float)layout.CenterY, (float)radius);
            return;
        }

        for (var k = 0; k < layout.AxisCount; k++)
        {
            var ratio = radius / layout.Radius;
            var (x, y) = layout.GetPoint(k, ratio);
            if (k == 0)
            {
                builder.MoveTo((float)x, (float)y);
            }
            else
            {
                builder.LineTo((float)x, (float)y);
            }
        }

        builder.Close();
    }

    private SKPath? BuildSeries(RadarLayout layout, RadarInterpolator display, int seriesIndex)
    {
        var builder = paints.Path;
        var points = 0;
        for (var k = 0; k < layout.AxisCount; k++)
        {
            if (!HasVertex(display, seriesIndex, k))
            {
                continue;
            }

            var (x, y) = GetVertex(layout, display, seriesIndex, k);
            if (points == 0)
            {
                builder.MoveTo((float)x, (float)y);
            }
            else
            {
                builder.LineTo((float)x, (float)y);
            }

            points++;
        }

        if (points == 0)
        {
            return null;
        }

        builder.Close();
        return builder.Detach();
    }

    private SKPath? BuildRuns(RadarLayout layout, RadarInterpolator display, int seriesIndex, bool area)
    {
        var builder = paints.Path;
        var count = layout.AxisCount;
        var empty = true;
        for (var start = 0; start < count; start++)
        {
            if (!HasVertex(display, seriesIndex, start) || HasVertex(display, seriesIndex, (start + count - 1) % count) || !HasVertex(display, seriesIndex, (start + 1) % count))
            {
                continue;
            }

            empty = false;
            if (area)
            {
                builder.MoveTo((float)layout.CenterX, (float)layout.CenterY);
            }

            for (var k = start; HasVertex(display, seriesIndex, k); k = (k + 1) % count)
            {
                var (x, y) = GetVertex(layout, display, seriesIndex, k);
                if (area || (k != start))
                {
                    builder.LineTo((float)x, (float)y);
                }
                else
                {
                    builder.MoveTo((float)x, (float)y);
                }
            }

            if (area)
            {
                builder.Close();
            }
        }

        return empty ? null : builder.Detach();
    }

    private void FindIsolated(RadarLayout layout, RadarInterpolator display, int seriesIndex)
    {
        var count = layout.AxisCount;
        for (var k = 0; k < count; k++)
        {
            if (HasVertex(display, seriesIndex, k) && !HasVertex(display, seriesIndex, (k + count - 1) % count) && !HasVertex(display, seriesIndex, (k + 1) % count))
            {
                isolated.Add((seriesIndex, k));
            }
        }
    }

    private SKPath BuildReveal(RadarLayout layout, double angle)
    {
        var builder = paints.Path;
        var x = (float)layout.CenterX;
        var y = (float)layout.CenterY;
        var radius = (float)(layout.Radius * 2);
        builder.MoveTo(x, y);
        builder.ArcTo(new SKRect(x - radius, y - radius, x + radius, y + radius), -90, (float)angle, false);
        builder.Close();
        return builder.Detach();
    }

    private void ReleasePaths()
    {
        foreach (var path in paths)
        {
            path?.Dispose();
        }

        foreach (var path in areas)
        {
            path?.Dispose();
        }

        paths.Clear();
        areas.Clear();
        isolated.Clear();
        gridPath?.Dispose();
        gridPath = null;
        revealPath?.Dispose();
        revealPath = null;
    }

    private void DrawGrid(SKCanvas canvas, ChartStyle style)
    {
        if (gridPath is not null)
        {
            canvas.DrawPath(gridPath, paints.Stroke(style.GridLineColor.ToSKColor(), (float)style.GridLineThickness, SKStrokeCap.Butt, SKStrokeJoin.Miter));
        }
    }

    private void ClearLevels(SKCanvas canvas, RadarLayout layout, RadarInterpolator display)
    {
        var levels = layout.Levels;
        var padding = (float)RadarLayout.LevelLabelPadding;
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < levels.Count; i++)
        {
            if (TryGetLevelBounds(layout, display, levels[i], out var bounds))
            {
                canvas.DrawRect((float)bounds.X - padding, (float)bounds.Y - padding, (float)bounds.Width + (padding * 2), (float)bounds.Height + (padding * 2), paints.Clear);
            }
        }
    }

    private void DrawLevels(SKCanvas canvas, RadarLayout layout, RadarInterpolator display, ChartStyle style)
    {
        var levels = layout.Levels;
        var color = style.MutedTextColor.ToSKColor();
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < levels.Count; i++)
        {
            if (TryGetLevelBounds(layout, display, levels[i], out var bounds))
            {
                text.DrawText(canvas, levels[i].Text, bounds, style.AxisLabelFontSize, Double.PositiveInfinity, color, style);
            }
        }
    }

    private void DrawAxisLabels(SKCanvas canvas, RadarLayout layout, bool category, ChartStyle style)
    {
        if (!layout.ShowsLabels)
        {
            return;
        }

        var color = style.SecondaryTextColor.ToSKColor();
        var emphasis = style.PrimaryTextColor.ToSKColor();
        var axes = layout.Axes;
        for (var k = 0; k < axes.Count; k++)
        {
            var axis = axes[k];
            if (axis.Text is { } label)
            {
                text.DrawText(canvas, label, axis.LabelBounds, style.AxisLabelFontSize, axis.LabelMaxWidth, category && selectedAxes.Contains(k) ? emphasis : color, style);
            }
        }
    }

    private void DrawSeries(SKCanvas canvas, RadarLayout layout, RadarInterpolator display, IReadOnlyList<RadarSeries> series, IReadOnlyList<SKColor> colors, RadarSelection selection, ChartStyle style)
    {
        var entrance = display.EntranceAlpha;
        var clip = revealPath;
        if (clip is not null)
        {
            canvas.Save();
            canvas.ClipPath(clip, SKClipOperation.Intersect, true);
        }

        for (var s = 0; (s < paths.Count) && (s < series.Count); s++)
        {
            var alpha = display.GetOpacity(s) * entrance * selection.Alpha(s);
            if ((paths[s] is { } path) && (alpha > 0) && (series[s].FillOpacity > 0))
            {
                canvas.DrawPath(areas[s] ?? path, paints.Fill(ChartColor.Fade(colors[s], alpha * series[s].FillOpacity)));
            }
        }

        for (var s = 0; (s < paths.Count) && (s < series.Count); s++)
        {
            var alpha = display.GetOpacity(s) * entrance * selection.Alpha(s);
            var thickness = (float)series[s].Thickness;
            if ((paths[s] is { } path) && (alpha > 0) && (thickness > 0))
            {
                canvas.DrawPath(path, paints.Stroke(ChartColor.Fade(colors[s], alpha), thickness));
            }
        }

        foreach (var (s, axis) in isolated)
        {
            DrawMarker(canvas, layout, display, s, axis, VertexMarkerSize / 2, (float)style.MarkerKnockout, colors[s], display.OverlayAlpha * entrance * selection.Alpha(s));
        }

        if (clip is not null)
        {
            canvas.Restore();
        }
    }

    private void DrawTrackedAxis(SKCanvas canvas, RadarLayout layout, RadarInteraction interaction, ChartStyle style)
    {
        var axis = interaction.TrackedAxis;
        if (!interaction.IsTracking || (axis < 0) || (axis >= layout.AxisCount) || (layout.Radius <= 0))
        {
            return;
        }

        var (x, y) = layout.GetPoint(axis, 1);
        canvas.DrawLine((float)layout.CenterX, (float)layout.CenterY, (float)x, (float)y, paints.Stroke(style.TrackballLineColor.ToSKColor(), 0, SKStrokeCap.Butt));
    }

    private void DrawMarkers(SKCanvas canvas, RadarLayout layout, RadarInterpolator display, IReadOnlyList<RadarSeries> series, IReadOnlyList<SKColor> colors, RadarInteraction interaction, float progress, ChartStyle style)
    {
        var overlay = display.OverlayAlpha * display.EntranceAlpha;
        var radius = VertexMarkerSize / 2;
        var knockout = (float)style.MarkerKnockout;
        if ((overlay <= 0) || (radius <= 0))
        {
            return;
        }

        var selected = interaction.Selected;
        var growing = SelectedMarkerStart + ((1 - SelectedMarkerStart) * progress);
        for (var i = 0; i < selectedAxes.Count; i++)
        {
            var target = selectedAxes[i];
            if (target < 0)
            {
                continue;
            }

            if (!selected.IsCategory)
            {
                var size = !interaction.Previous.IsCategory && (previousAxes.Count > 0) && interaction.Previous.Contains(selected[i]) ? 1 : growing;
                if (selected[i].Series < series.Count)
                {
                    DrawMarker(canvas, layout, display, selected[i].Series, target, radius * size, knockout * size, colors[selected[i].Series], overlay);
                }
            }
            else
            {
                var size = interaction.Previous.IsCategory && previousAxes.Contains(target) ? 1 : growing;
                for (var s = 0; s < series.Count; s++)
                {
                    DrawMarker(canvas, layout, display, s, target, radius * size, knockout * size, colors[s], overlay);
                }
            }
        }

        var axis = interaction.TrackedAxis;
        if (!interaction.IsTracking || (axis < 0) || (axis >= layout.AxisCount))
        {
            return;
        }

        var indices = interaction.TrackedIndices;
        for (var s = 0; (s < indices.Count) && (s < series.Count); s++)
        {
            if (indices[s] >= 0)
            {
                DrawMarker(canvas, layout, display, s, axis, radius, knockout, colors[s], overlay);
            }
        }
    }

    private void DrawMarker(SKCanvas canvas, RadarLayout layout, RadarInterpolator display, int seriesIndex, int axis, float radius, float knockout, SKColor color, double overlay)
    {
        var alpha = display.GetOpacity(seriesIndex) * overlay;
        var value = display.GetValue(seriesIndex, axis);
        if ((alpha <= 0) || !Double.IsFinite(value))
        {
            return;
        }

        var (x, y) = layout.GetPoint(axis, RadarLayout.GetRatio(value, display.Scale) * display.Growth);
        var center = new SKPoint((float)x, (float)y);
        if (knockout > 0)
        {
            canvas.DrawCircle(center, radius + knockout, paints.Clear);
        }

        canvas.DrawCircle(center, radius, paints.Fill(ChartColor.Fade(color, alpha)));
    }

    private void DrawLegend(SKCanvas canvas, RadarLayout layout, IReadOnlyList<RadarSeries> series, IReadOnlyList<SKColor> colors, ChartStyle style)
    {
        var legend = layout.Legend;
        if (!legend.IsVisible)
        {
            return;
        }

        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < legend.Items.Count; i++)
        {
            var item = legend.Items[i];
            if (item.SeriesIndex >= series.Count)
            {
                continue;
            }

            var source = series[item.SeriesIndex];
            var marker = item.Marker;
            var color = source.IsVisible ? colors[item.SeriesIndex] : ChartColor.Fade(colors[item.SeriesIndex], style.DimmedOpacity);
            canvas.DrawCircle((float)marker.CenterX, (float)marker.CenterY, (float)marker.Height / 2, paints.Fill(color));
            var textColor = source.IsVisible ? style.SecondaryTextColor : style.MutedTextColor;
            text.DrawText(canvas, source.Title ?? String.Empty, item.Text, style.LegendFontSize, item.TextMaxWidth, textColor.ToSKColor(), style);
        }

        if (legend.OverflowCount > 0)
        {
            text.DrawText(canvas, legend.OverflowText, legend.OverflowBounds, style.LegendFontSize, Double.PositiveInfinity, style.MutedTextColor.ToSKColor(), style);
        }
    }

    private void DrawTooltip(SKCanvas canvas, IReadOnlyList<SKColor> colors, RadarInteraction interaction, ChartStyle style, float width, float height)
    {
        if (!interaction.IsTracking || !interaction.TooltipVisible || (interaction.TooltipHeader is not { } header))
        {
            return;
        }

        ChartTooltipPainter.Draw(canvas, text, paints, header, interaction.TrackedTexts, colors, interaction.TrackPoint, style, width, height);
    }
}
