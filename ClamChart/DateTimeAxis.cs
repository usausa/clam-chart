namespace ClamChart;

using ClamChart.Data;
using ClamChart.Layout;

public sealed class DateTimeAxis : ChartAxis
{
    public static readonly BindableProperty MinimumProperty = BindableProperty.Create(nameof(Minimum), typeof(DateTime?), typeof(DateTimeAxis), propertyChanged: OnBoundsChanged);
    public static readonly BindableProperty MaximumProperty = BindableProperty.Create(nameof(Maximum), typeof(DateTime?), typeof(DateTimeAxis), propertyChanged: OnBoundsChanged);
    public static readonly BindableProperty IntervalTypeProperty = BindableProperty.Create(nameof(IntervalType), typeof(ChartDateTimeIntervalType), typeof(DateTimeAxis), ChartDateTimeIntervalType.Auto, propertyChanged: OnLayoutChanged);
    public static readonly BindableProperty IntervalProperty = BindableProperty.Create(nameof(Interval), typeof(double?), typeof(DateTimeAxis), validateValue: static (_, value) => ValidatePositive(value, nameof(Interval)), propertyChanged: OnLayoutChanged);
    public static readonly BindableProperty WindowSizeProperty = BindableProperty.Create(nameof(WindowSize), typeof(TimeSpan?), typeof(DateTimeAxis), validateValue: static (_, value) => ValidateWindowSize(value, nameof(WindowSize)), propertyChanged: OnBoundsChanged);
    public static readonly BindableProperty LabelFormatterProperty = BindableProperty.Create(nameof(LabelFormatter), typeof(Func<DateTime, string>), typeof(DateTimeAxis), propertyChanged: OnLabelFormatterChanged);

    private Func<double, string>? tickFormatter;

    public DateTime? Minimum
    {
        get => (DateTime?)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public DateTime? Maximum
    {
        get => (DateTime?)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public ChartDateTimeIntervalType IntervalType
    {
        get => (ChartDateTimeIntervalType)GetValue(IntervalTypeProperty);
        set => SetValue(IntervalTypeProperty, value);
    }

    public double? Interval
    {
        get => (double?)GetValue(IntervalProperty);
        set => SetValue(IntervalProperty, value);
    }

    public TimeSpan? WindowSize
    {
        get => (TimeSpan?)GetValue(WindowSizeProperty);
        set => SetValue(WindowSizeProperty, value);
    }

    public Func<DateTime, string>? LabelFormatter
    {
        get => (Func<DateTime, string>?)GetValue(LabelFormatterProperty);
        set => SetValue(LabelFormatterProperty, value);
    }

    internal override ChartAxisKind Kind => ChartAxisKind.DateTime;

    internal override AxisLayoutOptions CreateOptions(AxisContext context) =>
        CreateCommonOptions(context) with
        {
            Clock = context.Clock,
            Range = new AxisRangeOptions { Minimum = WindowSize is null ? ToTicks(Minimum, context.Clock) : null, Maximum = ToTicks(Maximum, context.Clock), Window = WindowSize?.Ticks },
            TimeInterval = (IntervalType != ChartDateTimeIntervalType.Auto) && (Interval is { } interval) ? TimeInterval.FromUnits(IntervalType, interval) : null,
            MinimumTimeUnit = IntervalType,
            FirstDayOfWeek = context.Culture.DateTimeFormat.FirstDayOfWeek,
            LabelFormatter = tickFormatter
        };

    private static double? ToTicks(DateTime? value, ChartClock clock) => value is { } time ? clock.ToUtcTicks(time) : null;

    private static bool ValidateWindowSize(object? value, string name) =>
        (value is not TimeSpan span) || (span > TimeSpan.Zero) ? true : throw new ArgumentOutOfRangeException(name, value, "The value must be greater than zero.");

    private static void OnBoundsChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((ChartAxis)bindable).ResetBounds();

    private static void OnLabelFormatterChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var axis = (DateTimeAxis)bindable;
        var formatter = (Func<DateTime, string>?)newValue;
        axis.tickFormatter = formatter is null ? null : ticks => formatter(ChartDateTime.FromTicks(ticks));
        axis.Owner?.InvalidateLayout();
    }
}
