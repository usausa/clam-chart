namespace ClamChart;

using ClamChart.Data;

public abstract class RangeSeries : ChartSeries
{
    public static readonly BindableProperty LowKeyProperty = BindableProperty.Create(nameof(LowKey), typeof(string), typeof(RangeSeries), propertyChanged: OnDataChanged);
    public static readonly BindableProperty HighKeyProperty = BindableProperty.Create(nameof(HighKey), typeof(string), typeof(RangeSeries), propertyChanged: OnDataChanged);
    public static readonly BindableProperty LowSelectorProperty = BindableProperty.Create(nameof(LowSelector), typeof(Func<object, double?>), typeof(RangeSeries), propertyChanged: OnDataChanged);
    public static readonly BindableProperty HighSelectorProperty = BindableProperty.Create(nameof(HighSelector), typeof(Func<object, double?>), typeof(RangeSeries), propertyChanged: OnDataChanged);

    public string? LowKey
    {
        get => (string?)GetValue(LowKeyProperty);
        set => SetValue(LowKeyProperty, value);
    }

    public string? HighKey
    {
        get => (string?)GetValue(HighKeyProperty);
        set => SetValue(HighKeyProperty, value);
    }

    public Func<object, double?>? LowSelector
    {
        get => (Func<object, double?>?)GetValue(LowSelectorProperty);
        set => SetValue(LowSelectorProperty, value);
    }

    public Func<object, double?>? HighSelector
    {
        get => (Func<object, double?>?)GetValue(HighSelectorProperty);
        set => SetValue(HighSelectorProperty, value);
    }

    internal RangeSeries()
    {
    }

    internal override ChartValueOptions CreateValueOptions(IChartAccessorProvider? accessors, string? xKey, ChartClock clock) =>
        base.CreateValueOptions(accessors, xKey, clock) with
        {
            YKey = HighKey,
            ValueSelector = HighSelector,
            LowKey = LowKey,
            LowSelector = LowSelector
        };
}
