namespace ClamChart;

using ClamChart.Layout;

public sealed class RangeAreaSeries : RangeSeries
{
    public static readonly BindableProperty FillOpacityProperty = BindableProperty.Create(nameof(FillOpacity), typeof(double), typeof(RangeAreaSeries), 0.35d, validateValue: static (_, value) => ValidateOpacity(value, nameof(FillOpacity)), propertyChanged: OnRenderChanged);
    public static readonly BindableProperty InterpolationProperty = BindableProperty.Create(nameof(Interpolation), typeof(ChartLineInterpolation), typeof(RangeAreaSeries), ChartLineInterpolation.Linear, propertyChanged: OnLayoutChanged);
    public static readonly BindableProperty ConnectNullsProperty = BindableProperty.Create(nameof(ConnectNulls), typeof(bool), typeof(RangeAreaSeries), false, propertyChanged: OnLayoutChanged);
    public static readonly BindableProperty MaxGapProperty = BindableProperty.Create(nameof(MaxGap), typeof(TimeSpan?), typeof(RangeAreaSeries), propertyChanged: OnLayoutChanged);

    public double FillOpacity
    {
        get => (double)GetValue(FillOpacityProperty);
        set => SetValue(FillOpacityProperty, value);
    }

    public ChartLineInterpolation Interpolation
    {
        get => (ChartLineInterpolation)GetValue(InterpolationProperty);
        set => SetValue(InterpolationProperty, value);
    }

    public bool ConnectNulls
    {
        get => (bool)GetValue(ConnectNullsProperty);
        set => SetValue(ConnectNullsProperty, value);
    }

    public TimeSpan? MaxGap
    {
        get => (TimeSpan?)GetValue(MaxGapProperty);
        set => SetValue(MaxGapProperty, value);
    }

    internal override ChartSeriesKind Kind => ChartSeriesKind.RangeArea;

    internal override CartesianSeries CreateLayoutSeries() =>
        base.CreateLayoutSeries() with
        {
            Interpolation = Interpolation,
            ConnectNulls = ConnectNulls,
            MaxGap = MaxGap
        };
}
