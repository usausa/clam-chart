namespace ClamChart.Layout;

using System.Globalization;
using System.Runtime.InteropServices;

using ClamChart.Rendering;

internal sealed class CartesianLayout : IDisposable
{
    public const double LabelGap = 4;

    public const double TitleGap = 4;

    public const double LegendGap = 8;

    public const double LabelSpacing = 8;

    public const double VerticalLabelRatio = 1d / 3;

    public const double LegendTableHeightRatio = 0.35;

    public const double BubbleOutline = 1;

    public const string NameHeader = "Name";

    private const string CountFormat = "N0";

    private const double RotatedLabelRatio = 1d / 3;

    private const int MaxWindowShifts = 3;

    private static readonly IReadOnlyList<string?> NoCategories = [];

    private static readonly (ChartLegendValues Value, ChartLegendSortKey Key, string Header)[] LegendColumns =
    [
        (ChartLegendValues.Last, ChartLegendSortKey.Last, "Last *"),
        (ChartLegendValues.First, ChartLegendSortKey.First, "First *"),
        (ChartLegendValues.Min, ChartLegendSortKey.Min, "Min"),
        (ChartLegendValues.Max, ChartLegendSortKey.Max, "Max"),
        (ChartLegendValues.Mean, ChartLegendSortKey.Mean, "Mean"),
        (ChartLegendValues.Total, ChartLegendSortKey.Total, "Total"),
        (ChartLegendValues.Count, ChartLegendSortKey.Count, "Count"),
        (ChartLegendValues.Range, ChartLegendSortKey.Range, "Range"),
        (ChartLegendValues.Difference, ChartLegendSortKey.Difference, "Difference")
    ];

    private readonly List<SeriesGeometry> geometries = [];
    private readonly List<AxisLayout> axes = [];
    private readonly List<LegendEntry> legendEntries = [];
    private readonly List<string> legendHeaders = [];
    private readonly List<ChartLegendSortKey> legendHeaderKeys = [];
    private readonly List<string> legendValues = [];
    private readonly List<double> legendSortValues = [];
    private readonly List<int> legendOrder = [];
    private readonly List<LegendEntry> sortedEntries = [];
    private readonly List<string> sortedValues = [];
    private readonly List<double> slotWidths = [];
    private readonly List<double> sortedX = [];
    private readonly List<(int Last, int Minimum, int Maximum)> labelPoints = [];
    private readonly List<DataLabel> dataLabels = [];
    private readonly List<CartesianAnnotation> annotations = [];
    private readonly List<SeriesTones> tones = [];
    private readonly List<ChartThreshold> primaryThresholds = [];
    private readonly List<ChartThreshold> secondaryThresholds = [];
    private readonly CategoryMerger categories = new();
    private readonly StackCalculator stacks = new();
    private TimeLabelPrecision? timePrecision;
    private (double Minimum, double Maximum) positionRange;
    private (double Low, double High) visibleRange;
    private double windowShift;
    private int legendSortColumn = -1;
    private bool legendSortDescending;

    public ChartRect Bounds { get; private set; }

    public ChartRect PlotBounds { get; private set; }

    public ChartOrientation Orientation { get; private set; }

    public AxisLayout XAxis { get; } = new();

    public AxisLayout YAxis { get; } = new();

    public AxisLayout SecondaryYAxis { get; } = new();

    public bool HasSecondaryAxis { get; private set; }

    public LegendLayout Legend { get; } = new();

    public IReadOnlyList<SeriesGeometry> Geometries => geometries;

    public IReadOnlyList<string?> Categories => XAxis.Options.Kind == ChartAxisKind.Category ? categories.Categories : NoCategories;

    public int BarSlotCount => stacks.BarSlotCount;

    public double BubbleExtent { get; private set; }

    public double BarColumnWidth { get; private set; } = 1;

    public IReadOnlyList<DataLabel> DataLabels => dataLabels;

    public double DataLabelHeight { get; private set; }

    public bool GlowEnabled { get; private set; }

    public IReadOnlyList<CartesianAnnotation> Annotations => annotations;

    public void Dispose()
    {
        foreach (var geometry in geometries)
        {
            geometry.Dispose();
        }

        geometries.Clear();
        stacks.Dispose();
    }

    public AxisLayout GetValueAxis(ChartAxisTarget target) =>
        (target == ChartAxisTarget.Secondary) && HasSecondaryAxis ? SecondaryYAxis : YAxis;

    public SeriesTones GetTones(int seriesIndex) => tones[seriesIndex];

    public IReadOnlyList<ChartThreshold> GetThresholds(ChartAxisTarget target) => GetThresholdList(target);

    public ChartLegendSortKey? GetLegendSortKey(int column) =>
        (column >= 0) && (column < legendHeaderKeys.Count) ? legendHeaderKeys[column] : null;

    public string GetTrackingLabel(double x, IReadOnlyList<CartesianSeries> series)
    {
        if ((XAxis.Options.Kind != ChartAxisKind.DateTime) || !XAxis.HasDefaultFormat)
        {
            return XAxis.GetLabelText(x, Categories);
        }

        timePrecision ??= GetTimePrecision(series);
        return XAxis.GetTrackingTimeText(x, timePrecision.Value);
    }

    public void ClearTexts()
    {
        XAxis.ClearTexts();
        YAxis.ClearTexts();
        SecondaryYAxis.ClearTexts();
    }

    public void Update(double width, double height, Thickness padding, ChartStyle style, CultureInfo culture, CartesianLayoutOptions options, IReadOnlyList<CartesianSeries> series, IChartTextMeasurer measurer)
    {
        timePrecision = null;
        Orientation = options.Orientation;
        GlowEnabled = options.GlowEnabled;
        Bounds = new ChartRect(padding.Left, padding.Top, Math.Max(0, width - padding.HorizontalThickness), Math.Max(0, height - padding.VerticalThickness));
        HasSecondaryAxis = options.SecondaryYAxis is not null;
        ConfigureAxes(options, culture);
        PrepareAnnotations(options);
        PrepareThresholds(options.Thresholds);
        PrepareSeries(series, options.StackMode);
        SizeBubbles(series);
        YAxis.IsPercent = IsPercentAxis(series, ChartAxisTarget.Primary, options.StackMode);
        SecondaryYAxis.IsPercent = HasSecondaryAxis && IsPercentAxis(series, ChartAxisTarget.Secondary, options.StackMode);
        windowShift = 0;
        for (var i = 0; i <= MaxWindowShifts; i++)
        {
            Arrange(width, height, style, culture, options, series, measurer);
            var shift = GetWindowShift();
            if (shift.Equals(windowShift))
            {
                break;
            }

            windowShift = shift;
        }

        PrepareTones();
        PrepareDataLabels(series, options, style, culture, measurer);
    }

    private void Arrange(double width, double height, ChartStyle style, CultureInfo culture, CartesianLayoutOptions options, IReadOnlyList<CartesianSeries> series, IChartTextMeasurer measurer)
    {
        PrepareVisibleRange(series);
        PrepareLegend(series, options, culture);

        var titleLineHeight = measurer.GetLineHeight(style.AxisTitleFontSize);
        var legendVisible = options.LegendVisible && (legendEntries.Count > 0);
        var legendRows = legendVisible && (options.LegendPosition is ChartLegendPosition.Top or ChartLegendPosition.Bottom);
        var legendHeight = legendRows ? MeasureLegendRows(options, measurer, style) : 0;
        if (!legendRows)
        {
            Legend.Clear();
        }

        var top = Bounds.Y + (legendRows && (options.LegendPosition == ChartLegendPosition.Top) ? legendHeight + LegendGap : 0);
        var bottom = Bounds.Bottom - (legendRows && (options.LegendPosition == ChartLegendPosition.Bottom) ? legendHeight + LegendGap : 0);
        var titleRowTop = top;
        if (ForVerticalAxes(static axis => axis.ShowsTitle && !axis.RotatesTitle))
        {
            top += titleLineHeight + TitleGap;
        }

        var verticalLabels = ForVerticalAxes(static axis => axis.ShowsLabels);
        var verticalLineHeight = GetVerticalLineHeight(measurer);
        var labelOffset = Math.Max(LabelGap, verticalLabels ? verticalLineHeight / 2 : 0);
        foreach (var axis in axes)
        {
            axis.MeasureLabelHeight(Categories, measurer, (Bounds.Height * RotatedLabelRatio) - labelOffset);
        }

        top += GetHorizontalExtent(AxisSide.Top, titleLineHeight, labelOffset, verticalLabels, verticalLineHeight);
        bottom -= GetHorizontalExtent(AxisSide.Bottom, titleLineHeight, labelOffset, verticalLabels, verticalLineHeight);
        var endSide = GetEndSide();
        var extent = options.LiveIndicatorExtent;
        if (endSide == AxisSide.Top)
        {
            top = Math.Max(top, extent);
        }
        else if (endSide == AxisSide.Bottom)
        {
            bottom = Math.Min(bottom, height - extent);
        }

        var plotHeight = Math.Max(0, bottom - top);

        ResolveAxes(true, series, plotHeight, measurer, Bounds.Width * VerticalLabelRatio);
        var left = Bounds.X + GetVerticalExtent(AxisSide.Left, titleLineHeight);
        var right = Bounds.Right - GetVerticalExtent(AxisSide.Right, titleLineHeight);
        if (legendVisible && !legendRows)
        {
            var legendWidth = MeasureLegendSide(options, right - left, plotHeight, measurer, style);
            if (!Legend.IsVisible)
            {
                Legend.Clear();
            }
            else if (options.LegendPosition == ChartLegendPosition.Left)
            {
                Legend.Offset(Bounds.X, top);
                left += legendWidth + LegendGap;
            }
            else
            {
                Legend.Offset(Bounds.Right - legendWidth, top);
                right -= legendWidth + LegendGap;
            }
        }

        if (endSide == AxisSide.Right)
        {
            right = Math.Min(right, width - extent);
        }
        else if (endSide == AxisSide.Left)
        {
            left = Math.Max(left, extent);
        }

        PlotBounds = new ChartRect(left, top, Math.Max(0, right - left), plotHeight);
        ResolveAxes(false, series, PlotBounds.Width, measurer, Double.PositiveInfinity);
        UpdateBarColumnWidth(series);
        foreach (var axis in axes)
        {
            axis.Place(PlotBounds, Bounds, measurer, measurer.GetLineHeight(axis.Options.LabelFontSize), labelOffset);
        }

        PlaceBars(series, style);
        PlaceTitles(series, measurer, style, titleRowTop, titleLineHeight, labelOffset);
        if (legendRows)
        {
            Legend.Offset(Bounds.X, options.LegendPosition == ChartLegendPosition.Top ? Bounds.Y : Bounds.Bottom - legendHeight);
        }
    }

    public static double GetBubbleSize(double value, double largest, double minimum, double maximum)
    {
        var ratio = (largest > 0) && (value > 0) ? Math.Min(value / largest, 1) : 0;
        return GetBubbleDiameter(ratio, minimum, maximum);
    }

    public static double GetRangeBubbleSize(double value, double smallest, double largest, double minimum, double maximum)
    {
        var range = largest - smallest;
        var ratio = range > 0 ? Math.Clamp((value - smallest) / range, 0, 1) : 0;
        return GetBubbleDiameter(ratio, minimum, maximum);
    }

    private static double GetBubbleDiameter(double ratio, double minimum, double maximum) =>
        Math.Sqrt((minimum * minimum) + (((maximum * maximum) - (minimum * minimum)) * ratio));

    private static double GetBubbleSize(CartesianSeries item, double value, double smallest, double highest)
    {
        var minimum = item.MinBubbleSize;
        var maximum = Math.Max(item.MaxBubbleSize, minimum);
        return item.SizeIncludesZero ? GetBubbleSize(value, Math.Max(0, highest), minimum, maximum) : GetRangeBubbleSize(value, smallest, highest, minimum, maximum);
    }

    private static bool IsVertical(AxisSide side) => side is AxisSide.Left or AxisSide.Right;

    private static (double Minimum, double Maximum) Pad((double Minimum, double Maximum) range, double padding, double length)
    {
        var (minimum, maximum) = range;
        if ((padding <= 0) || !(length > padding * 2) || !Double.IsFinite(minimum) || !Double.IsFinite(maximum))
        {
            return range;
        }

        var extra = (maximum - minimum) / (1 - (padding * 2 / length)) * padding / length;
        return (minimum - extra, maximum + extra);
    }

    private AxisSide GetEndSide() =>
        XAxis.IsVertical
            ? XAxis.Options.IsInversed ? AxisSide.Bottom : AxisSide.Top
            : XAxis.Options.IsInversed ? AxisSide.Left : AxisSide.Right;

    private static AxisSide GetOppositeSide(AxisSide side) => side switch
    {
        AxisSide.Left => AxisSide.Right,
        AxisSide.Right => AxisSide.Left,
        AxisSide.Top => AxisSide.Bottom,
        _ => AxisSide.Top
    };

    private static double GetBarWidth(CartesianSeries series, double slot) =>
        Math.Min(slot, series.MaxBarWidth);

    private static double GetBarWidthRatio(IReadOnlyList<CartesianSeries> series)
    {
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var s = 0; s < series.Count; s++)
        {
            var item = series[s];
            if ((item.Kind is ChartSeriesKind.Bar or ChartSeriesKind.RangeBar) && item.IsVisible)
            {
                return item.BarWidthRatio;
            }
        }

        return CartesianSeries.DefaultBarWidthRatio;
    }

    private static (int Last, int Minimum, int Maximum) FindLabelPoints(SeriesGeometry geometry, (double Low, double High) range)
    {
        var last = -1;
        var minimum = -1;
        var maximum = -1;
        var values = geometry.Value;
        for (var i = 0; i < geometry.Count; i++)
        {
            if (!IsLabelPoint(geometry, i, range))
            {
                continue;
            }

            last = i;
            if ((minimum < 0) || (values[i] < values[minimum]))
            {
                minimum = i;
            }

            if ((maximum < 0) || (values[i] > values[maximum]))
            {
                maximum = i;
            }
        }

        return (last, minimum, maximum);
    }

    private static bool IsLabelPoint(SeriesGeometry geometry, int index, (double Low, double High) range)
    {
        var x = geometry.X[index];
        return Double.IsFinite(x) && (x >= range.Low) && (x <= range.High) && Double.IsFinite(geometry.End[index]) && Double.IsFinite(geometry.Value[index]);
    }

    internal static string FormatValue(double value, CartesianSeries series, AxisLayout axis, bool percent, CultureInfo culture)
    {
        if ((series.ValueFormatter is not null) || (series.ValueConverter is not null) || !series.ValueFormat.IsDefault)
        {
            return ChartTextFormat.FormatValue(value, series.ValueFormatter, series.ValueConverter, series.ValueFormat, culture);
        }

        var options = axis.Options;
        if ((percent || !axis.IsPercent) && ((options.LabelFormatter is not null) || (options.LabelConverter is not null) || !options.LabelFormat.IsDefault))
        {
            return ChartTextFormat.FormatValue(value, options.LabelFormatter, options.LabelConverter, options.LabelFormat, culture);
        }

        return percent ? (value / 100).ToString("P0", culture) : CompactNumberFormat.Format(value, culture);
    }

    private void ConfigureAxes(CartesianLayoutOptions options, CultureInfo culture)
    {
        var vertical = options.Orientation == ChartOrientation.Vertical;
        var xOpposite = options.XAxis.Position == ChartAxisPosition.Opposite;
        var yOpposite = options.YAxis.Position == ChartAxisPosition.Opposite;
        var xSide = vertical ? (xOpposite ? AxisSide.Top : AxisSide.Bottom) : (xOpposite ? AxisSide.Right : AxisSide.Left);
        var ySide = vertical ? (yOpposite ? AxisSide.Right : AxisSide.Left) : (yOpposite ? AxisSide.Top : AxisSide.Bottom);
        XAxis.Configure(vertical ? options.XAxis : options.XAxis with { IsInversed = !options.XAxis.IsInversed }, xSide, culture);
        YAxis.Configure(options.YAxis, ySide, culture);
        SecondaryYAxis.Configure(options.SecondaryYAxis ?? options.YAxis with { IsVisible = false }, GetOppositeSide(ySide), culture);
        axes.Clear();
        axes.Add(XAxis);
        axes.Add(YAxis);
        if (HasSecondaryAxis)
        {
            axes.Add(SecondaryYAxis);
        }
    }

    private void PrepareSeries(IReadOnlyList<CartesianSeries> series, ChartStackMode mode)
    {
        while (geometries.Count < series.Count)
        {
            geometries.Add(new SeriesGeometry());
            tones.Add(new SeriesTones());
        }

        while (geometries.Count > series.Count)
        {
            geometries[^1].Dispose();
            geometries.RemoveAt(geometries.Count - 1);
            tones.RemoveAt(tones.Count - 1);
        }

        for (var s = 0; s < series.Count; s++)
        {
            var data = series[s].Data;
            var geometry = geometries[s];
            geometry.Reset(data.Count);
            geometry.SetColorValues(data.ColorValue);
            geometry.Connect(series[s].ConnectNulls, (XAxis.Options.Kind == ChartAxisKind.DateTime) && (series[s].MaxGap is { Ticks: > 0 } gap) ? gap.Ticks : Double.PositiveInfinity);
            data.X.CopyTo(geometry.X);
            tones[s].Update(series[s].Thresholds, series[s].ColorBy);
        }

        if (XAxis.Options.Kind == ChartAxisKind.Category)
        {
            categories.Merge(series, geometries);
        }

        foreach (var geometry in geometries)
        {
            geometry.UpdateSorted();
        }

        stacks.Calculate(series, geometries, mode);
    }

    private void PrepareTones()
    {
        for (var s = 0; s < tones.Count; s++)
        {
            if (tones[s].IsActive && !tones[s].IsSplit)
            {
                var index = FindLastPoint(geometries[s], visibleRange);
                tones[s].SetLast(index >= 0 ? geometries[s].PaintedValue[index] : Double.NaN);
            }
        }
    }

    private static int FindLastPoint(SeriesGeometry geometry, (double Low, double High) range)
    {
        var last = geometry.Count - 1;
        while ((last >= 0) && !IsLabelPoint(geometry, last, range))
        {
            last--;
        }

        return last;
    }

    private void PrepareVisibleRange(IReadOnlyList<CartesianSeries> series)
    {
        positionRange = GetPositionRange(series);
        if (XAxis.Options.Kind == ChartAxisKind.Category)
        {
            visibleRange = (Double.NegativeInfinity, Double.PositiveInfinity);
            return;
        }

        if (AxisRangeResolver.GetWindow(positionRange.Maximum + windowShift, XAxis.Options.Range) is { } window)
        {
            visibleRange = window;
            return;
        }

        var (minimum, maximum) = AxisRangeResolver.GetFixedBounds(XAxis.Options.Range);
        visibleRange = (minimum ?? Double.NegativeInfinity, maximum ?? Double.PositiveInfinity);
    }

    private double GetWindowShift()
    {
        var range = XAxis.Options.Range;
        var length = XAxis.IsVertical ? PlotBounds.Height : PlotBounds.Width;
        return (XAxis.Options.Kind == ChartAxisKind.DateTime) && (range.Window is { } window) && (range.Maximum is null) && (length > BubbleExtent * 2) ? Math.Round(BubbleExtent * window / length) : 0;
    }

    private void PrepareLegend(IReadOnlyList<CartesianSeries> series, CartesianLayoutOptions options, CultureInfo culture)
    {
        legendEntries.Clear();
        legendHeaders.Clear();
        legendHeaderKeys.Clear();
        legendValues.Clear();
        legendSortValues.Clear();
        legendSortColumn = -1;
        legendSortDescending = options.LegendSortMode == ChartSortMode.Descending;
        var table = options.LegendMode == ChartLegendMode.Table;
        if (options.LegendVisible)
        {
            legendHeaders.Add(NameHeader);
            legendHeaderKeys.Add(ChartLegendSortKey.Name);
            foreach (var (value, key, header) in LegendColumns)
            {
                if ((options.LegendValues & value) != 0)
                {
                    legendHeaders.Add(header);
                    legendHeaderKeys.Add(key);
                }
            }
        }

        for (var s = 0; s < series.Count; s++)
        {
            var item = series[s];
            if (!item.LegendVisible || String.IsNullOrEmpty(item.Title))
            {
                continue;
            }

            if (legendHeaders.Count <= 1)
            {
                legendEntries.Add(new LegendEntry(s, item.Title, GetLegendMarker(item)));
                continue;
            }

            var statistics = MeasureLegendValues(s, item);
            legendEntries.Add(new LegendEntry(s, item.Title, GetLegendMarker(item), null, table || (statistics.Count == 0) ? null : CreateLegendTexts(statistics, item, culture)));
            if (table)
            {
                AddLegendValues(statistics, item, options.LegendSortBy, culture);
            }
        }

        if (options.LegendVisible && table && (options.LegendSortMode != ChartSortMode.None))
        {
            SortLegend(options, culture);
        }
    }

    private static LegendMarkerKind GetLegendMarker(CartesianSeries series)
    {
        if (series.IsDashed)
        {
            return LegendMarkerKind.Dash;
        }

        return series.Kind == ChartSeriesKind.Line ? LegendMarkerKind.Line : LegendMarkerKind.Dot;
    }

    private void SortLegend(CartesianLayoutOptions options, CultureInfo culture)
    {
        var column = legendHeaderKeys.IndexOf(options.LegendSortBy);
        if (column < 0)
        {
            return;
        }

        legendSortColumn = column;
        legendOrder.Clear();
        for (var i = 0; i < legendEntries.Count; i++)
        {
            legendOrder.Add(i);
        }

        var byName = options.LegendSortBy == ChartLegendSortKey.Name;
        CollectionsMarshal.AsSpan(legendOrder).Sort(new LegendOrder(legendEntries, legendSortValues, byName, legendSortDescending, culture.CompareInfo));
        sortedEntries.Clear();
        sortedEntries.AddRange(legendEntries);
        sortedValues.Clear();
        sortedValues.AddRange(legendValues);
        legendEntries.Clear();
        legendValues.Clear();
        var columns = legendHeaders.Count - 1;
        foreach (var index in legendOrder)
        {
            legendEntries.Add(sortedEntries[index]);
            for (var c = 0; (c < columns) && ((index * columns) + c < sortedValues.Count); c++)
            {
                legendValues.Add(sortedValues[(index * columns) + c]);
            }
        }
    }

    private LegendStatistics MeasureLegendValues(int seriesIndex, CartesianSeries series)
    {
        var (low, high) = visibleRange;
        var geometry = geometries[seriesIndex];
        var x = geometry.X;
        var y = geometry.IsRange ? geometry.Value : series.Data.Y;
        var first = Double.NaN;
        var last = Double.NaN;
        var minimum = Double.NaN;
        var maximum = Double.NaN;
        var total = 0d;
        var count = 0;
        for (var i = 0; i < y.Length; i++)
        {
            var value = y[i];
            if (!Double.IsFinite(x[i]) || !Double.IsFinite(value) || (x[i] < low) || (x[i] > high))
            {
                continue;
            }

            first = count == 0 ? value : first;
            last = value;
            Include(value, ref minimum, ref maximum);
            total += value;
            count++;
        }

        return new LegendStatistics(count, first, last, minimum, maximum, total);
    }

    private string[] CreateLegendTexts(in LegendStatistics statistics, CartesianSeries series, CultureInfo culture)
    {
        var texts = new string[legendHeaders.Count - 1];
        for (var i = 0; i < texts.Length; i++)
        {
            texts[i] = legendHeaders[i + 1] + ": " + FormatLegendValue(statistics, legendHeaderKeys[i + 1], series, culture);
        }

        return texts;
    }

    private void AddLegendValues(in LegendStatistics statistics, CartesianSeries series, ChartLegendSortKey sortBy, CultureInfo culture)
    {
        for (var i = 1; i < legendHeaderKeys.Count; i++)
        {
            legendValues.Add(FormatLegendValue(statistics, legendHeaderKeys[i], series, culture));
        }

        legendSortValues.Add(statistics.GetValue(sortBy));
    }

    private string FormatLegendValue(in LegendStatistics statistics, ChartLegendSortKey key, CartesianSeries series, CultureInfo culture)
    {
        var value = statistics.GetValue(key);
        if (!Double.IsFinite(value))
        {
            return String.Empty;
        }

        return key == ChartLegendSortKey.Count ? value.ToString(CountFormat, culture) : FormatValue(value, series, GetValueAxis(series.Axis), false, culture);
    }

    private double MeasureLegendRows(CartesianLayoutOptions options, IChartTextMeasurer measurer, ChartStyle style) =>
        options.LegendMode == ChartLegendMode.Table
            ? Legend.MeasureTable(legendEntries, legendHeaders, legendValues, Bounds.Width, Bounds.Height * LegendTableHeightRatio, measurer, style.LegendFontSize, style.LegendMarkerSize, legendSortColumn, legendSortDescending)
            : Legend.MeasureRows(legendEntries, Bounds.Width, measurer, style.LegendFontSize, style.LegendMarkerSize, options.LegendMaxRows);

    private double MeasureLegendSide(CartesianLayoutOptions options, double width, double height, IChartTextMeasurer measurer, ChartStyle style)
    {
        if (options.LegendMode != ChartLegendMode.Table)
        {
            return Legend.MeasureSide(legendEntries, width, height, LegendGap, measurer, style.LegendFontSize, style.LegendMarkerSize, options.LegendWidth);
        }

        if (width - options.LegendWidth - LegendGap < options.LegendWidth * LegendLayout.SidePlotRatio)
        {
            Legend.Clear();
            return 0;
        }

        Legend.MeasureTable(legendEntries, legendHeaders, legendValues, options.LegendWidth, height, measurer, style.LegendFontSize, style.LegendMarkerSize, legendSortColumn, legendSortDescending);
        return options.LegendWidth;
    }

    private bool ForVerticalAxes(Func<AxisLayout, bool> predicate)
    {
        foreach (var axis in axes)
        {
            if (axis.IsVertical && predicate(axis))
            {
                return true;
            }
        }

        return false;
    }

    private double GetVerticalLineHeight(IChartTextMeasurer measurer)
    {
        var height = 0d;
        foreach (var axis in axes)
        {
            if (IsVertical(axis.Side) && axis.ShowsLabels)
            {
                height = Math.Max(height, measurer.GetLineHeight(axis.Options.LabelFontSize));
            }
        }

        return height;
    }

    private double GetHorizontalExtent(AxisSide side, double titleLineHeight, double labelOffset, bool verticalLabels, double verticalLineHeight)
    {
        var extent = 0d;
        var labels = false;
        foreach (var axis in axes)
        {
            if (axis.Side == side)
            {
                labels |= axis.ShowsLabels;
                extent += (axis.ShowsLabels ? labelOffset + axis.LabelHeight : 0) + (axis.ShowsTitle ? TitleGap + titleLineHeight : 0);
            }
        }

        return verticalLabels && !labels ? extent + (verticalLineHeight / 2) : extent;
    }

    private double GetVerticalExtent(AxisSide side, double titleLineHeight)
    {
        var extent = 0d;
        foreach (var axis in axes)
        {
            if (axis.Side != side)
            {
                continue;
            }

            if (axis.ShowsLabels)
            {
                extent += axis.LabelWidth + LabelGap;
            }

            if (axis.RotatesTitle)
            {
                extent += titleLineHeight + TitleGap;
            }
        }

        return extent;
    }

    private void ResolveAxes(bool vertical, IReadOnlyList<CartesianSeries> series, double length, IChartTextMeasurer measurer, double maxLabelWidth)
    {
        if (IsVertical(XAxis.Side) == vertical)
        {
            var (minimum, maximum) = XAxis.Options.Range.Window is null ? Pad(positionRange, BubbleExtent, length) : (positionRange.Minimum, positionRange.Maximum + windowShift);
            XAxis.Resolve(minimum, maximum, length, Categories, null, measurer, XAxis.Options.LabelFontSize, maxLabelWidth);
        }

        if (IsVertical(YAxis.Side) == vertical)
        {
            var (minimum, maximum) = Pad(GetValueRange(series, ChartAxisTarget.Primary), GetBubbleExtent(series, ChartAxisTarget.Primary), length);
            YAxis.Resolve(minimum, maximum, length, NoCategories, null, measurer, YAxis.Options.LabelFontSize, maxLabelWidth);
            if (HasSecondaryAxis)
            {
                (minimum, maximum) = Pad(GetValueRange(series, ChartAxisTarget.Secondary), GetBubbleExtent(series, ChartAxisTarget.Secondary), length);
                SecondaryYAxis.Resolve(minimum, maximum, length, NoCategories, YAxis, measurer, SecondaryYAxis.Options.LabelFontSize, maxLabelWidth);
            }
        }
    }

    private void SizeBubbles(IReadOnlyList<CartesianSeries> series)
    {
        var smallest = Double.PositiveInfinity;
        var highest = Double.NegativeInfinity;
        foreach (var item in series)
        {
            if (!item.IsBubble)
            {
                continue;
            }

            foreach (var value in item.Data.Size)
            {
                if (Double.IsFinite(value))
                {
                    smallest = Math.Min(smallest, value);
                    highest = Math.Max(highest, value);
                }
            }
        }

        BubbleExtent = 0;
        for (var s = 0; s < series.Count; s++)
        {
            var item = series[s];
            var sizes = geometries[s].Size;
            if (!item.IsBubble)
            {
                sizes.Fill(Double.NaN);
                continue;
            }

            var data = item.Data.Size;
            for (var i = 0; i < sizes.Length; i++)
            {
                var value = i < data.Length ? data[i] : Double.NaN;
                sizes[i] = Double.IsNaN(value) ? Double.NaN : GetBubbleSize(item, value, smallest, highest);
                if (item.IsVisible && Double.IsFinite(sizes[i]))
                {
                    BubbleExtent = Math.Max(BubbleExtent, (sizes[i] / 2) + BubbleOutline);
                }
            }
        }
    }

    private double GetBubbleExtent(IReadOnlyList<CartesianSeries> series, ChartAxisTarget target)
    {
        var extent = 0d;
        for (var s = 0; s < series.Count; s++)
        {
            var item = series[s];
            if (!item.IsBubble || !item.IsVisible || (GetValueAxis(item.Axis) != GetValueAxis(target)))
            {
                continue;
            }

            foreach (var size in geometries[s].Size)
            {
                if (Double.IsFinite(size))
                {
                    extent = Math.Max(extent, (size / 2) + BubbleOutline);
                }
            }
        }

        return extent;
    }

    private (double Minimum, double Maximum) GetPositionRange(IReadOnlyList<CartesianSeries> series)
    {
        var minimum = Double.NaN;
        var maximum = Double.NaN;
        var bars = false;
        for (var s = 0; s < series.Count; s++)
        {
            if (!series[s].IsVisible)
            {
                continue;
            }

            bars |= series[s].Kind is ChartSeriesKind.Bar or ChartSeriesKind.RangeBar;
            foreach (var x in geometries[s].X)
            {
                if (Double.IsFinite(x))
                {
                    minimum = Double.IsNaN(minimum) ? x : Math.Min(minimum, x);
                    maximum = Double.IsNaN(maximum) ? x : Math.Max(maximum, x);
                }
            }
        }

        if (bars && (XAxis.Options.Kind != ChartAxisKind.Category))
        {
            var gap = GetMinimumBarGap(series);
            if (Double.IsFinite(gap))
            {
                return (minimum - (gap / 2), maximum + (gap / 2));
            }
        }

        // The range of 0 to 1 for a lone 0 would cut the bar in half
        if (bars && (XAxis.Options.Kind == ChartAxisKind.Numeric) && (minimum == 0) && (maximum == 0))
        {
            return (-1, 1);
        }

        return (minimum, maximum);
    }

    private (double Minimum, double Maximum) GetValueRange(IReadOnlyList<CartesianSeries> series, ChartAxisTarget target)
    {
        var (low, high) = visibleRange;
        var minimum = Double.NaN;
        var maximum = Double.NaN;
        for (var s = 0; s < series.Count; s++)
        {
            var item = series[s];
            if (!item.IsVisible || (GetValueAxis(item.Axis) != GetValueAxis(target)))
            {
                continue;
            }

            var geometry = geometries[s];
            var interpolation = item.Kind is ChartSeriesKind.Bar or ChartSeriesKind.RangeBar or ChartSeriesKind.Scatter ? (ChartLineInterpolation?)null : item.Interpolation;
            Include(geometry, geometry.End, interpolation, low, high, ref minimum, ref maximum);
            if (geometry.IsStacked || geometry.IsRange)
            {
                Include(geometry, geometry.Start, interpolation, low, high, ref minimum, ref maximum);
            }
        }

        IncludeAnnotations(GetValueAxis(target), ref minimum, ref maximum);
        return (minimum, maximum);
    }

    private void IncludeAnnotations(AxisLayout axis, ref double minimum, ref double maximum)
    {
        foreach (var annotation in annotations)
        {
            if ((annotation.Axis != ChartAnnotationAxis.Y) || (GetValueAxis(annotation.Target) != axis))
            {
                continue;
            }

            IncludeValue(annotation.From, ref minimum, ref maximum);
            IncludeValue(annotation.To, ref minimum, ref maximum);
        }
    }

    private static void IncludeValue(double value, ref double minimum, ref double maximum)
    {
        if (Double.IsFinite(value))
        {
            minimum = Double.IsNaN(minimum) ? value : Math.Min(minimum, value);
            maximum = Double.IsNaN(maximum) ? value : Math.Max(maximum, value);
        }
    }

    private void PrepareAnnotations(CartesianLayoutOptions options)
    {
        annotations.Clear();
        var time = XAxis.Options.Kind == ChartAxisKind.DateTime;
        foreach (var annotation in options.Annotations)
        {
            var (from, to) = annotation.Resolve(time && (annotation.Axis == ChartAnnotationAxis.X));
            if (Double.IsFinite(from) && Double.IsFinite(to))
            {
                annotations.Add(annotation with { From = Math.Min(from, to), To = Math.Max(from, to) });
            }
        }
    }

    private List<ChartThreshold> GetThresholdList(ChartAxisTarget target) =>
        (target == ChartAxisTarget.Secondary) && HasSecondaryAxis ? secondaryThresholds : primaryThresholds;

    private void PrepareThresholds(IList<ChartThreshold>? source)
    {
        primaryThresholds.Clear();
        secondaryThresholds.Clear();
        if (source is null)
        {
            return;
        }

        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < source.Count; i++)
        {
            ThresholdResolver.Insert(source[i], GetThresholdList(source[i].YAxis));
        }
    }

    private bool IsPercentAxis(IReadOnlyList<CartesianSeries> series, ChartAxisTarget target, ChartStackMode mode)
    {
        if (mode != ChartStackMode.Percent)
        {
            return false;
        }

        var percent = false;
        for (var s = 0; s < series.Count; s++)
        {
            var item = series[s];
            if (!item.IsVisible || (GetValueAxis(item.Axis) != GetValueAxis(target)))
            {
                continue;
            }

            if (!geometries[s].IsStacked)
            {
                return false;
            }

            percent = true;
        }

        return percent;
    }

    private TimeLabelPrecision GetTimePrecision(IReadOnlyList<CartesianSeries> series)
    {
        var precision = TimeLabelPrecision.Month;
        for (var s = 0; s < series.Count; s++)
        {
            if (series[s].IsVisible)
            {
                precision = TimeInterval.GetValuePrecision(geometries[s].X, precision, XAxis.Options.Clock);
            }
        }

        return precision;
    }

    private static void Include(SeriesGeometry geometry, ReadOnlySpan<double> values, ChartLineInterpolation? interpolation, double low, double high, ref double minimum, ref double maximum)
    {
        var x = geometry.X;
        var previous = -1;
        for (var i = 0; i < values.Length; i++)
        {
            if (!Double.IsFinite(x[i]) || !Double.IsFinite(values[i]))
            {
                previous = geometry.ConnectsNulls ? previous : -1;
                continue;
            }

            if ((x[i] >= low) && (x[i] <= high))
            {
                Include(values[i], ref minimum, ref maximum);
            }

            if ((interpolation is { } shape) && (previous >= 0) && !geometry.IsCut(previous, i))
            {
                IncludeEdge(x[previous], values[previous], x[i], values[i], low, shape, ref minimum, ref maximum);
                IncludeEdge(x[previous], values[previous], x[i], values[i], high, shape, ref minimum, ref maximum);
            }

            previous = i;
        }
    }

    private static void IncludeEdge(double x0, double value0, double x1, double value1, double edge, ChartLineInterpolation interpolation, ref double minimum, ref double maximum)
    {
        if ((edge > Math.Min(x0, x1)) && (edge < Math.Max(x0, x1)))
        {
            var value = interpolation switch
            {
                ChartLineInterpolation.StepAfter => value0,
                ChartLineInterpolation.StepBefore => value1,
                _ => value0 + ((value1 - value0) * (edge - x0) / (x1 - x0))
            };
            Include(value, ref minimum, ref maximum);
        }
    }

    private static void Include(double value, ref double minimum, ref double maximum)
    {
        minimum = Double.IsNaN(minimum) ? value : Math.Min(minimum, value);
        maximum = Double.IsNaN(maximum) ? value : Math.Max(maximum, value);
    }

    private double GetMinimumBarGap(IReadOnlyList<CartesianSeries> series)
    {
        var gap = Double.PositiveInfinity;
        for (var s = 0; s < series.Count; s++)
        {
            var geometry = geometries[s];
            if ((series[s].Kind is not (ChartSeriesKind.Bar or ChartSeriesKind.RangeBar)) || !series[s].IsVisible)
            {
                continue;
            }

            var x = geometry.IsSorted ? geometry.X : SortX(geometry.X);
            for (var i = 1; i < x.Length; i++)
            {
                var difference = x[i] - x[i - 1];
                if (difference > 0)
                {
                    gap = Math.Min(gap, difference);
                }
            }
        }

        return gap;
    }

    private Span<double> SortX(ReadOnlySpan<double> x)
    {
        sortedX.Clear();
        foreach (var value in x)
        {
            if (Double.IsFinite(value))
            {
                sortedX.Add(value);
            }
        }

        sortedX.Sort();
        return CollectionsMarshal.AsSpan(sortedX);
    }

    private void UpdateBarColumnWidth(IReadOnlyList<CartesianSeries> series)
    {
        if (XAxis.Options.Kind == ChartAxisKind.Category)
        {
            BarColumnWidth = 1;
            return;
        }

        var gap = GetMinimumBarGap(series);
        BarColumnWidth = Double.IsFinite(gap) ? gap : XAxis.Scale.Span;
    }

    private void PlaceBars(IReadOnlyList<CartesianSeries> series, ChartStyle style)
    {
        var count = BarSlotCount;
        var length = IsVertical(XAxis.Side) ? PlotBounds.Height : PlotBounds.Width;
        if ((count == 0) || !(length > 0))
        {
            return;
        }

        var units = XAxis.Scale.Span / length;
        var column = BarColumnWidth / units;
        var group = column * GetBarWidthRatio(series);
        var gap = count > 1 ? Math.Min(style.SegmentGap, group / count / 3) : 0;
        var slot = Math.Max(0, (group - ((count - 1) * gap)) / count);
        slotWidths.Clear();
        for (var i = 0; i < count; i++)
        {
            slotWidths.Add(0);
        }

        for (var s = 0; s < series.Count; s++)
        {
            var index = geometries[s].BarSlot;
            if (index >= 0)
            {
                slotWidths[index] = Math.Max(slotWidths[index], GetBarWidth(series[s], slot));
            }
        }

        var total = (count - 1) * gap;
        foreach (var width in slotWidths)
        {
            total += width;
        }

        for (var s = 0; s < series.Count; s++)
        {
            var geometry = geometries[s];
            var index = geometry.BarSlot;
            if (index < 0)
            {
                continue;
            }

            var start = -total / 2;
            for (var i = 0; i < index; i++)
            {
                start += slotWidths[i] + gap;
            }

            var end = start + slotWidths[index];
            var hitStart = index == 0 ? -column / 2 : start - (gap / 2);
            var hitEnd = index == count - 1 ? column / 2 : end + (gap / 2);
            geometry.PlaceBar((start + end) / 2 * units, GetBarWidth(series[s], slot) * units, hitStart * units, hitEnd * units);
        }
    }

    private void PrepareDataLabels(IReadOnlyList<CartesianSeries> series, CartesianLayoutOptions options, ChartStyle style, CultureInfo culture, IChartTextMeasurer measurer)
    {
        dataLabels.Clear();
        labelPoints.Clear();
        DataLabelHeight = measurer.GetLineHeight(style.DataLabelFontSize);
        var mode = options.DataLabelsMode;
        if (mode == ChartDataLabelsMode.None)
        {
            return;
        }

        for (var s = 0; s < series.Count; s++)
        {
            labelPoints.Add(series[s].IsVisible && (series[s].Kind != ChartSeriesKind.RangeArea) ? FindLabelPoints(geometries[s], visibleRange) : (-1, -1, -1));
        }

        var all = mode == ChartDataLabelsMode.All;
        var last = all || (mode == ChartDataLabelsMode.Last);
        var extremes = all || (mode == ChartDataLabelsMode.MinMax);
        for (var s = 0; s < series.Count; s++)
        {
            if (last && (labelPoints[s].Last >= 0))
            {
                AddDataLabel(series, s, labelPoints[s].Last, options.StackMode, style, culture, measurer);
            }
        }

        for (var s = 0; s < series.Count; s++)
        {
            var (end, _, maximum) = labelPoints[s];
            if (extremes && (maximum >= 0) && !(last && (maximum == end)))
            {
                AddDataLabel(series, s, maximum, options.StackMode, style, culture, measurer);
            }
        }

        for (var s = 0; s < series.Count; s++)
        {
            var (end, minimum, maximum) = labelPoints[s];
            if (extremes && (minimum >= 0) && (minimum != maximum) && !(last && (minimum == end)))
            {
                AddDataLabel(series, s, minimum, options.StackMode, style, culture, measurer);
            }
        }

        if (!all)
        {
            return;
        }

        for (var s = 0; s < series.Count; s++)
        {
            var (end, minimum, maximum) = labelPoints[s];
            if (end < 0)
            {
                continue;
            }

            var geometry = geometries[s];
            for (var i = 0; i < end; i++)
            {
                if ((i != minimum) && (i != maximum) && IsLabelPoint(geometry, i, visibleRange))
                {
                    AddDataLabel(series, s, i, options.StackMode, style, culture, measurer);
                }
            }
        }
    }

    private void AddDataLabel(IReadOnlyList<CartesianSeries> series, int seriesIndex, int index, ChartStackMode mode, ChartStyle style, CultureInfo culture, IChartTextMeasurer measurer)
    {
        var item = series[seriesIndex];
        var geometry = geometries[seriesIndex];
        var percent = geometry.IsStacked && (mode == ChartStackMode.Percent);
        var axis = GetValueAxis(item.Axis);
        var text = FormatValue(geometry.Value[index], item, axis, percent, culture);
        dataLabels.Add(new DataLabel(seriesIndex, index, text, measurer.Measure(text, style.DataLabelFontSize, Double.PositiveInfinity)));
        if (geometry.IsRange)
        {
            var low = FormatValue(geometry.Start[index], item, axis, false, culture);
            dataLabels.Add(new DataLabel(seriesIndex, index, low, measurer.Measure(low, style.DataLabelFontSize, Double.PositiveInfinity), true));
        }
    }

    private void PlaceTitles(IReadOnlyList<CartesianSeries> series, IChartTextMeasurer measurer, ChartStyle style, double titleRowTop, double titleLineHeight, double labelOffset)
    {
        var both = ForVerticalAxes(static axis => axis.ShowsTitle && !axis.RotatesTitle && (axis.Side == AxisSide.Left)) && ForVerticalAxes(static axis => axis.ShowsTitle && !axis.RotatesTitle && (axis.Side == AxisSide.Right));
        foreach (var axis in axes)
        {
            var markers = GetTitleMarkerCount(series, axis);
            if (axis.RotatesTitle)
            {
                axis.MeasureTitle(measurer, style.AxisTitleFontSize, PlotBounds.Height, markers, style.LegendMarkerSize);
                var labels = axis.ShowsLabels ? axis.LabelWidth + LabelGap : 0;
                var x = axis.Side == AxisSide.Left ? PlotBounds.X - labels - TitleGap - titleLineHeight : PlotBounds.Right + labels + TitleGap;
                axis.PlaceRotatedTitle(new ChartRect(x, PlotBounds.Y, titleLineHeight, PlotBounds.Height), titleLineHeight, markers, style.LegendMarkerSize);
                continue;
            }

            ChartRect row;
            if (axis.IsVertical)
            {
                axis.MeasureTitle(measurer, style.AxisTitleFontSize, both ? (Bounds.Width - LabelGap) / 2 : Bounds.Width, markers, style.LegendMarkerSize);
                row = new ChartRect(Bounds.X, titleRowTop, Bounds.Width, titleLineHeight);
            }
            else
            {
                axis.MeasureTitle(measurer, style.AxisTitleFontSize, PlotBounds.Width, markers, style.LegendMarkerSize);
                var labels = axis.ShowsLabels ? labelOffset + axis.LabelHeight : 0;
                var y = axis.Side == AxisSide.Top ? PlotBounds.Y - labels - TitleGap - titleLineHeight : PlotBounds.Bottom + labels + TitleGap;
                row = new ChartRect(PlotBounds.X, y, PlotBounds.Width, titleLineHeight);
            }

            axis.PlaceTitle(row, titleLineHeight, markers, style.LegendMarkerSize);
        }
    }

    private int GetTitleMarkerCount(IReadOnlyList<CartesianSeries> series, AxisLayout axis)
    {
        if (!HasSecondaryAxis || (axis == XAxis))
        {
            return 0;
        }

        var count = 0;
        // ReSharper disable once ForCanBeConvertedToForeach
        for (var s = 0; s < series.Count; s++)
        {
            var item = series[s];
            if (item.IsVisible && (GetValueAxis(item.Axis) == axis))
            {
                count++;
            }
        }

        return count;
    }

    private readonly struct LegendOrder(List<LegendEntry> entries, List<double> values, bool byName, bool descending, CompareInfo compare) : IComparer<int>
    {
        private const CompareOptions NameOptions = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.NumericOrdering;

        public int Compare(int x, int y)
        {
            var result = byName ? compare.Compare(entries[x].Text, entries[y].Text, NameOptions) : GetValue(x).CompareTo(GetValue(y));
            if (descending)
            {
                result = -result;
            }

            return result != 0 ? result : x.CompareTo(y);
        }

        private double GetValue(int index) =>
            (index < values.Count) && !Double.IsNaN(values[index]) ? values[index] : Double.NegativeInfinity;
    }
}
