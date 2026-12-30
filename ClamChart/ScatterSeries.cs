namespace ClamChart;

using ClamChart.Data;
using ClamChart.Layout;

public class ScatterSeries : ChartSeries
{
    public static readonly BindableProperty MarkerSizeProperty = BindableProperty.Create(nameof(MarkerSize), typeof(double), typeof(ScatterSeries), 8d, validateValue: static (_, value) => ValidateSize(value, nameof(MarkerSize)), propertyChanged: OnRenderChanged);
    public static readonly BindableProperty MarkerShapeProperty = BindableProperty.Create(nameof(MarkerShape), typeof(ChartMarkerShape), typeof(ScatterSeries), ChartMarkerShape.Circle, propertyChanged: OnRenderChanged);
    public static readonly BindableProperty FillOpacityProperty = BindableProperty.Create(nameof(FillOpacity), typeof(double?), typeof(ScatterSeries), validateValue: static (_, value) => ValidateOpacity(value, nameof(FillOpacity)), propertyChanged: OnRenderChanged);
    public static readonly BindableProperty ColorKeyProperty = BindableProperty.Create(nameof(ColorKey), typeof(string), typeof(ScatterSeries), propertyChanged: OnDataChanged);
    public static readonly BindableProperty ColorSelectorProperty = BindableProperty.Create(nameof(ColorSelector), typeof(Func<object, double?>), typeof(ScatterSeries), propertyChanged: OnDataChanged);

    public double MarkerSize
    {
        get => (double)GetValue(MarkerSizeProperty);
        set => SetValue(MarkerSizeProperty, value);
    }

    public ChartMarkerShape MarkerShape
    {
        get => (ChartMarkerShape)GetValue(MarkerShapeProperty);
        set => SetValue(MarkerShapeProperty, value);
    }

    public double? FillOpacity
    {
        get => (double?)GetValue(FillOpacityProperty);
        set => SetValue(FillOpacityProperty, value);
    }

    public string? ColorKey
    {
        get => (string?)GetValue(ColorKeyProperty);
        set => SetValue(ColorKeyProperty, value);
    }

    public Func<object, double?>? ColorSelector
    {
        get => (Func<object, double?>?)GetValue(ColorSelectorProperty);
        set => SetValue(ColorSelectorProperty, value);
    }

    internal override ChartSeriesKind Kind => ChartSeriesKind.Scatter;

    internal override ChartValueOptions CreateValueOptions(IChartAccessorProvider? accessors, string? xKey, ChartClock clock) =>
        (ColorKey is null) && (ColorSelector is null)
            ? base.CreateValueOptions(accessors, xKey, clock)
            : base.CreateValueOptions(accessors, xKey, clock) with
            {
                ColorValueKey = ColorKey,
                ColorValueSelector = ColorSelector
            };
}
