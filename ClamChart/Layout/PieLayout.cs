namespace ClamChart.Layout;

using System.Globalization;
using System.Runtime.InteropServices;

using ClamChart.Data;
using ClamChart.Rendering;

internal sealed class PieLayout
{
    public const double LegendGap = 8;

    public const double LabelRadius = 0.62;

    public const double CenterPadding = 4;

    public const double CaptionGap = 2;

    public const double MaxCenterFontSize = 32;

    public const double MinCenterFontSize = 6;

    public const double OutsideLineLength = 8;

    public const double OutsideLineRun = 8;

    public const double OutsideTextGap = 4;

    public const double OutsideLabelGap = 2;

    public const double MinOutsideRadiusRatio = 0.5;

    public const int TotalCenterKey = -1;

    public const int SumCenterKey = -2;

    public const string HiddenPercentText = "-";

    private const double CenterFontRatio = 0.5;

    private const double CaptionFontRatio = 0.45;

    private const double MinExtent = 1e-6;

    private const double Tolerance = 1e-6;

    private const int FitAttempts = 3;

    private readonly List<PieCandidate> candidates = [];
    private readonly List<PieCandidate> hiddenCandidates = [];
    private readonly List<PieCandidate> allCandidates = [];
    private readonly List<int> ranks = [];
    private readonly List<PieSlice> slices = [];
    private readonly List<PieSlice> hiddenSlices = [];
    private readonly List<PieCenterText> sliceCenters = [];
    private readonly List<(int Stamp, PieCenterText Text)> sums = [];
    private readonly List<LegendEntry> legendEntries = [];
    private readonly List<PieOutsideLabel> outsideLabels = [];
    private readonly List<OutsideCandidate> outsideCandidates = [];
    private CultureInfo centerCulture = CultureInfo.InvariantCulture;

    public ChartRect Bounds { get; private set; }

    public ChartRect PieBounds { get; private set; }

    public double CenterX { get; private set; }

    public double CenterY { get; private set; }

    public double OuterRadius { get; private set; }

    public double InnerRadius { get; private set; }

    public double StartAngle { get; private set; }

    public double SweepAngle { get; private set; } = 360;

    public double Gap { get; private set; }

    public double Total { get; private set; }

    public bool HasNegativeValues { get; private set; }

    public bool ShowsLabels { get; private set; }

    public ChartPieLabelsMode LabelsMode { get; private set; }

    public double LabelHeight { get; private set; }

    public ChartLegendValueMode LegendValueMode { get; private set; }

    public IReadOnlyList<PieSlice> Slices => slices;

    public IReadOnlyList<PieSlice> HiddenSlices => hiddenSlices;

    public LegendLayout Legend { get; } = new();

    public PieCenterText Center { get; private set; }

    public IReadOnlyList<PieCenterText> SliceCenters => sliceCenters;

    public IReadOnlyList<PieOutsideLabel> OutsideLabels => outsideLabels;

    public ChartValueFormatting CenterFormatting { get; private set; } = ChartValueFormatting.Default;

    public static double Normalize(double angle)
    {
        var value = angle % 360;
        return value < 0 ? value + 360 : value;
    }

    public static double GetClockAngle(double dx, double dy) => Math.Atan2(dx, -dy) * 180 / Math.PI;

    public static (double X, double Y) GetDirection(double clockAngle)
    {
        var radians = clockAngle * Math.PI / 180;
        return (Math.Sin(radians), -Math.Cos(radians));
    }

    public static (double Left, double Top, double Right, double Bottom) GetUnitBounds(double startAngle, double sweepAngle, double innerRatio)
    {
        if (sweepAngle >= 360)
        {
            return (-1, -1, 1, 1);
        }

        var left = Double.PositiveInfinity;
        var top = Double.PositiveInfinity;
        var right = Double.NegativeInfinity;
        var bottom = Double.NegativeInfinity;
        var (startX, startY) = GetDirection(startAngle);
        var (endX, endY) = GetDirection(startAngle + sweepAngle);
        Include(ref left, ref top, ref right, ref bottom, startX, startY);
        Include(ref left, ref top, ref right, ref bottom, endX, endY);
        Include(ref left, ref top, ref right, ref bottom, startX * innerRatio, startY * innerRatio);
        Include(ref left, ref top, ref right, ref bottom, endX * innerRatio, endY * innerRatio);
        for (var k = 0; k < 4; k++)
        {
            var angle = k * 90d;
            if (Normalize(angle - startAngle) <= sweepAngle)
            {
                var (x, y) = GetDirection(angle);
                Include(ref left, ref top, ref right, ref bottom, x, y);
            }
        }

        return (left, top, right, bottom);
    }

    public double GetAngle(double fraction) => StartAngle + (SweepAngle * fraction);

    public PieSlice GetLegendSlice(int index) => index < slices.Count ? slices[index] : hiddenSlices[index - slices.Count];

    public bool IsHiddenLegendSlice(int index) => index >= slices.Count;

    public double GetLabelRadius() => InnerRadius > 0 ? (OuterRadius + InnerRadius) / 2 : OuterRadius * LabelRadius;

    public void Update(double width, double height, Thickness padding, ChartStyle style, CultureInfo culture, PieLayoutOptions options, DataSnapshot data, IChartTextMeasurer measurer)
    {
        Bounds = new ChartRect(padding.Left, padding.Top, Math.Max(0, width - padding.HorizontalThickness), Math.Max(0, height - padding.VerticalThickness));
        StartAngle = options.StartAngle;
        SweepAngle = options.SweepAngle;
        Gap = options.Gap;
        LabelsMode = options.LabelsMode;
        ShowsLabels = LabelsMode != ChartPieLabelsMode.None;
        LabelHeight = measurer.GetLineHeight(style.DataLabelFontSize);
        LegendValueMode = options.LegendValueMode;
        BuildSlices(data, options, style, culture, measurer);
        PlaceLegend(options, style, measurer);
        PlacePie(options);
        PlaceOutsideLabels(options);
        PrepareCenters(options, style, culture, measurer);
    }

    public PieCenterText GetCenter(SelectionPoints? selected, ChartStyle style, IChartTextMeasurer measurer)
    {
        var center = FindSelectedCenter(selected, style, measurer, out _);
        return center.IsVisible ? center : Center;
    }

    public int GetCenterKey(SelectionPoints? selected, ChartStyle style, IChartTextMeasurer measurer) =>
        FindSelectedCenter(selected, style, measurer, out var key).IsVisible ? key : TotalCenterKey;

    public int FindSlice(int dataIndex)
    {
        if (dataIndex < 0)
        {
            return -1;
        }

        for (var i = 0; i < slices.Count; i++)
        {
            if (slices[i].DataIndex == dataIndex)
            {
                return i;
            }
        }

        return -1;
    }

    public (double X, double Y) GetExplodeOffset(int sliceIndex, double distance)
    {
        var slice = slices[sliceIndex];
        var (x, y) = GetDirection(GetAngle((slice.Start + slice.End) / 2));
        return (x * distance, y * distance);
    }

    public int FindSliceAt(double x, double y)
    {
        if (slices.Count == 0)
        {
            return -1;
        }

        var dx = x - CenterX;
        var dy = y - CenterY;
        var distance = Math.Sqrt((dx * dx) + (dy * dy));
        if ((distance < InnerRadius) || (distance > OuterRadius))
        {
            return -1;
        }

        var fraction = Normalize(GetClockAngle(dx, dy) - StartAngle) / SweepAngle;
        if (fraction > 1)
        {
            return -1;
        }

        for (var i = 0; i < slices.Count; i++)
        {
            if ((fraction < slices[i].End) || (i == slices.Count - 1))
            {
                return fraction >= slices[i].Start ? i : -1;
            }
        }

        return -1;
    }

    public ChartHit HitTest(double x, double y, SelectionPoints? exploded, double explodeOffset)
    {
        var items = Legend.Items;
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i].Bounds.Contains(x, y))
            {
                return new ChartHit(ChartHitKind.Legend, -1, items[i].SeriesIndex);
            }
        }

        if (explodeOffset > 0)
        {
            for (var i = 0; i < (exploded?.Count ?? 0); i++)
            {
                var slice = FindSlice(exploded![i].Index);
                if (slice < 0)
                {
                    continue;
                }

                var (dx, dy) = GetExplodeOffset(slice, explodeOffset);
                if (FindSliceAt(x - dx, y - dy) == slice)
                {
                    return new ChartHit(ChartHitKind.Item, -1, slice);
                }
            }
        }

        var index = FindSliceAt(x, y);
        var isMoved = (index >= 0) && (explodeOffset > 0) && (exploded is not null) && exploded.Contains(slices[index].DataIndex);
        return (index >= 0) && !isMoved ? new ChartHit(ChartHitKind.Item, -1, index) : ChartHit.None;
    }

    private static void Include(ref double left, ref double top, ref double right, ref double bottom, double x, double y)
    {
        left = Math.Min(left, x);
        top = Math.Min(top, y);
        right = Math.Max(right, x);
        bottom = Math.Max(bottom, y);
    }

    private static int CountKept(ReadOnlySpan<PieCandidate> sorted, double total, PieLayoutOptions options)
    {
        var small = 0;
        if (options.OthersThreshold > 0)
        {
            for (var k = sorted.Length - 1; (k >= 0) && (sorted[k].Value / total < options.OthersThreshold); k--)
            {
                small++;
            }
        }

        var kept = small >= 2 ? sorted.Length - small : sorted.Length;
        var limit = Math.Max(1, options.MaxSlices);
        var count = kept + (kept < sorted.Length ? 1 : 0);
        return count > limit ? limit - 1 : kept;
    }

    private static string? GetLabelText(ChartPieLabelContent content, string? label, string percent, string value) => content switch
    {
        ChartPieLabelContent.Value => value,
        ChartPieLabelContent.Label => String.IsNullOrEmpty(label) ? null : label,
        ChartPieLabelContent.LabelAndPercent => String.IsNullOrEmpty(label) ? percent : label + " " + percent,
        _ => percent
    };

    private static double RoundSize(double size) => Math.Floor(size * 2) / 2;

    private static bool IsHidden(string? label, IReadOnlySet<string>? hidden) =>
        (hidden is { Count: > 0 }) && !String.IsNullOrEmpty(label) && hidden.Contains(label);

    private static void SortSlices(Span<PieCandidate> items, ChartSortMode mode)
    {
        if (mode == ChartSortMode.Descending)
        {
            items.Sort(default(LargerFirst));
        }
        else if (mode == ChartSortMode.Ascending)
        {
            items.Sort(default(SmallerFirst));
        }
    }

    private void RankByData(int count, PieLayoutOptions options)
    {
        ranks.Clear();
        for (var i = 0; i < count; i++)
        {
            ranks.Add(-1);
        }

        allCandidates.Clear();
        allCandidates.AddRange(candidates);
        allCandidates.AddRange(hiddenCandidates);
        var total = 0d;
        foreach (var item in allCandidates)
        {
            total += item.Value;
        }

        var all = CollectionsMarshal.AsSpan(allCandidates);
        all.Sort(default(LargerFirst));
        var kept = CountKept(all, total, options);
        all[..kept].Sort(default(DataOrder));
        all[kept..].Sort(default(DataOrder));
        for (var k = 0; k < all.Length; k++)
        {
            ranks[all[k].Index] = k;
        }
    }

    private void BuildSlices(DataSnapshot data, PieLayoutOptions options, ChartStyle style, CultureInfo culture, IChartTextMeasurer measurer)
    {
        slices.Clear();
        hiddenSlices.Clear();
        candidates.Clear();
        hiddenCandidates.Clear();
        HasNegativeValues = false;
        var values = data.Y;
        var total = 0d;
        for (var i = 0; i < values.Length; i++)
        {
            var value = values[i];
            if (value < 0)
            {
                HasNegativeValues = true;
            }
            else if (Double.IsFinite(value) && (value > 0))
            {
                if (IsHidden(data.GetLabel(i), options.HiddenLabels))
                {
                    hiddenCandidates.Add(new PieCandidate(value, i, -1));
                }
                else
                {
                    candidates.Add(new PieCandidate(value, i, -1));
                    total += value;
                }
            }
        }

        if (candidates.Count == 0)
        {
            foreach (var candidate in hiddenCandidates)
            {
                candidates.Add(candidate);
                total += candidate.Value;
            }

            hiddenCandidates.Clear();
        }

        Total = Double.IsFinite(total) ? total : 0;
        if ((candidates.Count == 0) || (Total <= 0))
        {
            Total = 0;
            return;
        }

        RankByData(values.Length, options);
        var sorted = CollectionsMarshal.AsSpan(candidates);
        sorted.Sort(default(LargerFirst));
        var kept = CountKept(sorted, total, options);
        var shown = sorted[..kept];
        var hidden = CollectionsMarshal.AsSpan(hiddenCandidates);
        shown.Sort(default(DataOrder));
        hidden.Sort(default(DataOrder));
        for (var k = 0; k < shown.Length; k++)
        {
            shown[k] = shown[k] with { Rank = ranks[shown[k].Index] };
        }

        for (var k = 0; k < hidden.Length; k++)
        {
            hidden[k] = hidden[k] with { Rank = ranks[hidden[k].Index] };
        }

        SortSlices(shown, options.SortMode);
        SortSlices(hidden, options.SortMode);
        foreach (var item in hidden)
        {
            var text = ChartTextFormat.FormatValue(item.Value, options.ValueFormatter, options.ValueConverter, options.ValueFormat, culture);
            hiddenSlices.Add(new PieSlice(item.Index, item.Value, 0, 0, item.Rank, data.GetColor(item.Index), data.GetLabel(item.Index), HiddenPercentText, text, null, 0));
        }

        var cumulative = 0d;
        for (var k = 0; k < shown.Length; k++)
        {
            var item = shown[k];
            var start = cumulative / total;
            cumulative += item.Value;
            var end = (k == shown.Length - 1) && (kept == sorted.Length) ? 1 : Math.Min(1, cumulative / total);
            slices.Add(CreateSlice(item.Index, item.Value, start, end, item.Rank, data.GetColor(item.Index), data.GetLabel(item.Index), total, options, style, culture, measurer));
        }

        if (kept < sorted.Length)
        {
            var others = 0d;
            for (var k = kept; k < sorted.Length; k++)
            {
                others += sorted[k].Value;
            }

            slices.Add(CreateSlice(-1, others, Math.Min(1, cumulative / total), 1, -1, null, options.OthersLabel, total, options, style, culture, measurer));
        }
    }

    private PieSlice CreateSlice(int index, double value, double start, double end, int rank, Color? color, string? label, double total, PieLayoutOptions options, ChartStyle style, CultureInfo culture, IChartTextMeasurer measurer)
    {
        var percent = (value / total).ToString("P0", culture);
        var text = ChartTextFormat.FormatValue(value, options.ValueFormatter, options.ValueConverter, options.ValueFormat, culture);
        var labelText = ShowsLabels ? GetLabelText(options.LabelContent, label, percent, text) : null;
        var width = labelText is null ? 0 : measurer.Measure(labelText, style.DataLabelFontSize, Double.PositiveInfinity);
        return new PieSlice(index, value, start, end, rank, color, label, percent, text, labelText, width);
    }

    private static bool Precedes(PieSlice hidden, PieSlice slice, ChartSortMode mode) => mode switch
    {
        ChartSortMode.Descending => (hidden.Value > slice.Value) || (hidden.Value.Equals(slice.Value) && (hidden.DataIndex < slice.DataIndex)),
        ChartSortMode.Ascending => (hidden.Value < slice.Value) || (hidden.Value.Equals(slice.Value) && (hidden.DataIndex < slice.DataIndex)),
        _ => hidden.DataIndex < slice.DataIndex
    };

    private void AddLegendEntry(int index, PieSlice slice, ChartLegendValueMode mode)
    {
        if (String.IsNullOrEmpty(slice.Label))
        {
            return;
        }

        var value = mode switch
        {
            ChartLegendValueMode.Value => slice.ValueText,
            ChartLegendValueMode.Percent => slice.PercentText,
            _ => null
        };
        legendEntries.Add(new LegendEntry(index, slice.Label, LegendMarkerKind.Dot, value));
    }

    private void PlaceLegend(PieLayoutOptions options, ChartStyle style, IChartTextMeasurer measurer)
    {
        legendEntries.Clear();
        var others = -1;
        var next = 0;
        for (var i = 0; i < slices.Count; i++)
        {
            var slice = slices[i];
            if (slice.IsOthers)
            {
                others = i;
                continue;
            }

            for (; (next < hiddenSlices.Count) && Precedes(hiddenSlices[next], slice, options.SortMode); next++)
            {
                AddLegendEntry(slices.Count + next, hiddenSlices[next], options.LegendValueMode);
            }

            AddLegendEntry(i, slice, options.LegendValueMode);
        }

        for (; next < hiddenSlices.Count; next++)
        {
            AddLegendEntry(slices.Count + next, hiddenSlices[next], options.LegendValueMode);
        }

        if (others >= 0)
        {
            AddLegendEntry(others, slices[others], options.LegendValueMode);
        }

        var area = Bounds;
        PieBounds = area;
        if (!options.LegendVisible || (legendEntries.Count == 0))
        {
            Legend.Clear();
            return;
        }

        if (options.LegendPosition is ChartLegendPosition.Top or ChartLegendPosition.Bottom)
        {
            var height = Legend.MeasureRows(legendEntries, area.Width, measurer, style.LegendFontSize, style.LegendMarkerSize, options.LegendMaxRows);
            var top = options.LegendPosition == ChartLegendPosition.Top;
            Legend.Offset(area.X, top ? area.Y : area.Bottom - height);
            var used = Math.Min(area.Height, height + LegendGap);
            PieBounds = new ChartRect(area.X, top ? area.Y + used : area.Y, area.Width, area.Height - used);
            return;
        }

        var width = Legend.MeasureColumn(legendEntries, area.Height, measurer, style.LegendFontSize, style.LegendMarkerSize);
        if (area.Width - width - LegendGap < width * 2)
        {
            Legend.Clear();
            return;
        }

        var left = options.LegendPosition == ChartLegendPosition.Left;
        Legend.Offset(left ? area.X : area.Right - width, area.Y + Math.Max(0, (area.Height - Legend.Bounds.Height) / 2));
        PieBounds = new ChartRect(left ? area.X + width + LegendGap : area.X, area.Y, area.Width - width - LegendGap, area.Height);
    }

    private ChartRect GetPieArea(PieLayoutOptions options)
    {
        var margin = options.ExplodeMargin;
        return new ChartRect(PieBounds.X + margin, PieBounds.Y + margin, Math.Max(0, PieBounds.Width - (margin * 2)), Math.Max(0, PieBounds.Height - (margin * 2)));
    }

    private bool IsRightSide(PieSlice slice) => GetDirection(GetAngle((slice.Start + slice.End) / 2)).X >= 0;

    private void PlacePie(PieLayoutOptions options)
    {
        var area = GetPieArea(options);
        var bounds = GetUnitBounds(StartAngle, SweepAngle, options.InnerRadius);
        var (left, top, right, bottom) = bounds;
        var radius = Math.Max(0, Math.Min(area.Width / Math.Max(right - left, MinExtent), area.Height / Math.Max(bottom - top, MinExtent)));
        if ((LabelsMode == ChartPieLabelsMode.Outside) && TryPlaceWithOutsideLabels(area, bounds, radius, options.InnerRadius))
        {
            return;
        }

        OuterRadius = radius;
        InnerRadius = radius * options.InnerRadius;
        CenterX = area.CenterX - (radius * (left + right) / 2);
        CenterY = area.CenterY - (radius * (top + bottom) / 2);
    }

    private bool TryPlaceWithOutsideLabels(ChartRect area, (double Left, double Top, double Right, double Bottom) bounds, double radius, double innerRatio)
    {
        var reach = OutsideLineLength + OutsideLineRun + OutsideTextGap;
        var vertical = OutsideLineLength + (LabelHeight / 2);
        var height = Math.Max(bounds.Bottom - bounds.Top, MinExtent);
        var limit = Double.PositiveInfinity;
        while (true)
        {
            var (leftWidth, rightWidth) = MeasureOutsideLabels(limit);
            if ((leftWidth <= 0) && (rightWidth <= 0))
            {
                return false;
            }

            var leftReach = leftWidth > 0 ? reach + leftWidth : 0;
            var rightReach = rightWidth > 0 ? reach + rightWidth : 0;
            var leftUnits = leftWidth > 0 ? 1 : -bounds.Left;
            var rightUnits = rightWidth > 0 ? 1 : bounds.Right;
            var fitted = Math.Min((area.Width - leftReach - rightReach) / Math.Max(leftUnits + rightUnits, MinExtent), (area.Height - (vertical * 2)) / height);
            if (fitted >= radius * MinOutsideRadiusRatio)
            {
                OuterRadius = fitted;
                InnerRadius = fitted * innerRatio;
                CenterX = area.X + ((area.Width - (fitted * (leftUnits + rightUnits)) - leftReach - rightReach) / 2) + (fitted * leftUnits) + leftReach;
                CenterY = area.Y + ((area.Height - (fitted * height) - (vertical * 2)) / 2) + vertical - (fitted * bounds.Top);
                return true;
            }

            limit = Math.Max(leftWidth, rightWidth);
        }
    }

    private (double Left, double Right) MeasureOutsideLabels(double limit)
    {
        var left = 0d;
        var right = 0d;
        foreach (var slice in slices)
        {
            if ((slice.LabelText is null) || (slice.LabelWidth >= limit))
            {
                continue;
            }

            if (IsRightSide(slice))
            {
                right = Math.Max(right, slice.LabelWidth);
            }
            else
            {
                left = Math.Max(left, slice.LabelWidth);
            }
        }

        return (left, right);
    }

    private void PlaceOutsideLabels(PieLayoutOptions options)
    {
        outsideLabels.Clear();
        if (LabelsMode != ChartPieLabelsMode.Outside)
        {
            return;
        }

        for (var i = 0; i < slices.Count; i++)
        {
            outsideLabels.Add(default);
        }

        if (OuterRadius <= 0)
        {
            return;
        }

        var area = GetPieArea(options);
        PlaceOutsideSide(area, true);
        PlaceOutsideSide(area, false);
    }

    private void PlaceOutsideSide(ChartRect area, bool right)
    {
        var reach = OuterRadius + OutsideLineLength;
        var end = right ? CenterX + reach + OutsideLineRun : CenterX - reach - OutsideLineRun;
        var half = LabelHeight / 2;
        outsideCandidates.Clear();
        for (var i = 0; i < slices.Count; i++)
        {
            var slice = slices[i];
            if ((slice.LabelText is null) || (IsRightSide(slice) != right))
            {
                continue;
            }

            var x = right ? end + OutsideTextGap : end - OutsideTextGap - slice.LabelWidth;
            if ((x < area.X - Tolerance) || (x + slice.LabelWidth > area.Right + Tolerance))
            {
                continue;
            }

            var (_, y) = GetDirection(GetAngle((slice.Start + slice.End) / 2));
            var desired = CenterY + (reach * y) - half;
            outsideCandidates.Add(new OutsideCandidate(i, desired, desired));
        }

        CollectionsMarshal.AsSpan(outsideCandidates).Sort(default(UpperFirst));
        while (!SpreadOutsideLabels(area))
        {
            RemoveSmallestOutsideLabel();
        }

        foreach (var candidate in outsideCandidates)
        {
            var slice = slices[candidate.Slice];
            var middle = candidate.Top + half;
            var rise = middle - CenterY;
            var spread = Math.Sqrt(Math.Max(0, (reach * reach) - (rise * rise)));
            var x = right ? end + OutsideTextGap : end - OutsideTextGap - slice.LabelWidth;
            outsideLabels[candidate.Slice] = new PieOutsideLabel(new ChartRect(x, candidate.Top, slice.LabelWidth, LabelHeight), right ? CenterX + spread : CenterX - spread, middle, end);
        }
    }

    private bool SpreadOutsideLabels(ChartRect area)
    {
        var outside = CollectionsMarshal.AsSpan(outsideCandidates);
        if (outside.IsEmpty)
        {
            return true;
        }

        var next = area.Y;
        for (var k = 0; k < outside.Length; k++)
        {
            var top = Math.Max(outside[k].Desired, next);
            outside[k] = outside[k] with { Top = top };
            next = top + LabelHeight + OutsideLabelGap;
        }

        var limit = area.Bottom;
        for (var k = outside.Length - 1; k >= 0; k--)
        {
            var top = Math.Min(outside[k].Top, limit - LabelHeight);
            outside[k] = outside[k] with { Top = top };
            limit = top - OutsideLabelGap;
        }

        return outside[0].Top >= area.Y - Tolerance;
    }

    private void RemoveSmallestOutsideLabel()
    {
        var smallest = 0;
        for (var k = 1; k < outsideCandidates.Count; k++)
        {
            if (slices[outsideCandidates[k].Slice].Value <= slices[outsideCandidates[smallest].Slice].Value)
            {
                smallest = k;
            }
        }

        outsideCandidates.RemoveAt(smallest);
    }

    private void PrepareCenters(PieLayoutOptions options, ChartStyle style, CultureInfo culture, IChartTextMeasurer measurer)
    {
        sliceCenters.Clear();
        sums.Clear();
        centerCulture = culture;
        Center = default;
        CenterFormatting = new ChartValueFormatting(options.CenterFormatter, options.CenterConverter, options.CenterFormat, culture);
        var mode = options.CenterValueMode;
        if ((mode == ChartCenterValueMode.None) || (InnerRadius <= 0) || (slices.Count == 0))
        {
            return;
        }

        if (mode is ChartCenterValueMode.Auto or ChartCenterValueMode.Total)
        {
            Center = FitCenter(options.CenterValue ?? Total, options.CenterLabel, style, measurer);
        }

        if (!options.Selectable || (mode == ChartCenterValueMode.Total))
        {
            return;
        }

        foreach (var slice in slices)
        {
            var caption = String.IsNullOrEmpty(slice.Label) ? slice.PercentText : slice.Label + " " + slice.PercentText;
            sliceCenters.Add(slice.IsOthers ? default : FitCenter(slice.Value, caption, style, measurer));
        }
    }

    private PieCenterText FindSelectedCenter(SelectionPoints? selected, ChartStyle style, IChartTextMeasurer measurer, out int key)
    {
        key = TotalCenterKey;
        if ((selected is null) || (sliceCenters.Count == 0))
        {
            return default;
        }

        var count = 0;
        var first = -1;
        var sum = 0d;
        for (var i = 0; i < selected.Count; i++)
        {
            var slice = FindSlice(selected[i].Index);
            if (slice >= 0)
            {
                first = count == 0 ? slice : first;
                sum += slices[slice].Value;
                count++;
            }
        }

        if (count < 2)
        {
            key = first >= 0 ? slices[first].DataIndex : TotalCenterKey;
            return first >= 0 ? sliceCenters[first] : default;
        }

        key = SumCenterKey - selected.Stamp;
        foreach (var (stamp, text) in sums)
        {
            if (stamp == selected.Stamp)
            {
                return text;
            }
        }

        if (sums.Count > 1)
        {
            sums.RemoveAt(0);
        }

        var center = FitCenter(sum, (sum / Total).ToString("P0", centerCulture), style, measurer);
        sums.Add((selected.Stamp, center));
        return center;
    }

    private PieCenterText FitCenter(double number, string? caption, ChartStyle style, IChartTextMeasurer measurer)
    {
        var value = CenterFormatting.Format(number);
        var available = InnerRadius - CenterPadding;
        var valueSize = RoundSize(Math.Min(MaxCenterFontSize, InnerRadius * CenterFontRatio));
        for (var attempt = 0; attempt < FitAttempts; attempt++)
        {
            if ((available <= 0) || (valueSize < MinCenterFontSize))
            {
                return default;
            }

            var captionSize = RoundSize(Math.Min(style.LegendFontSize, valueSize * CaptionFontRatio));
            var text = !String.IsNullOrEmpty(caption) && (captionSize >= MinCenterFontSize) ? caption : null;
            var valueWidth = measurer.Measure(value, valueSize, Double.PositiveInfinity);
            var valueHeight = measurer.GetLineHeight(valueSize);
            var captionWidth = text is null ? 0 : measurer.Measure(text, captionSize, Double.PositiveInfinity);
            var captionHeight = text is null ? 0 : measurer.GetLineHeight(captionSize);
            var height = valueHeight + (text is null ? 0 : CaptionGap + captionHeight);
            var width = Math.Max(valueWidth, captionWidth);
            var (x, top, extent) = CenterTextFit.Place(width, height, CenterX, CenterY, PieBounds);
            if (extent <= available)
            {
                var valueBounds = new ChartRect(x - (valueWidth / 2), top, valueWidth, valueHeight);
                var captionBounds = text is null ? default : new ChartRect(x - (captionWidth / 2), top + valueHeight + CaptionGap, captionWidth, captionHeight);
                return new PieCenterText(value, text, valueSize, captionSize, valueBounds, captionBounds, number);
            }

            valueSize = RoundSize(valueSize * available / extent);
        }

        return default;
    }

    private readonly record struct PieCandidate(double Value, int Index, int Rank);

    private readonly record struct OutsideCandidate(int Slice, double Desired, double Top);

    private readonly struct UpperFirst : IComparer<OutsideCandidate>
    {
        public int Compare(OutsideCandidate x, OutsideCandidate y)
        {
            var value = x.Desired.CompareTo(y.Desired);
            return value != 0 ? value : x.Slice.CompareTo(y.Slice);
        }
    }

    private readonly struct LargerFirst : IComparer<PieCandidate>
    {
        public int Compare(PieCandidate x, PieCandidate y)
        {
            var value = y.Value.CompareTo(x.Value);
            return value != 0 ? value : x.Index.CompareTo(y.Index);
        }
    }

    private readonly struct SmallerFirst : IComparer<PieCandidate>
    {
        public int Compare(PieCandidate x, PieCandidate y)
        {
            var value = x.Value.CompareTo(y.Value);
            return value != 0 ? value : x.Index.CompareTo(y.Index);
        }
    }

    private readonly struct DataOrder : IComparer<PieCandidate>
    {
        public int Compare(PieCandidate x, PieCandidate y) => x.Index.CompareTo(y.Index);
    }
}
