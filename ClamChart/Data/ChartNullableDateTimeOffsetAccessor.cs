namespace ClamChart.Data;

internal sealed class ChartNullableDateTimeOffsetAccessor<TItem>(Func<TItem, DateTimeOffset?> getter) : ChartAccessor
    where TItem : class
{
    public override ChartValueKind Kind => ChartValueKind.Time;

    public override Type ItemType => typeof(TItem);

    public override Type ValueType => typeof(DateTimeOffset?);

    public override double GetTime(object? item, ChartClock clock) => item is null ? Double.NaN : GetTicks(item, clock) ?? Double.NaN;

    public override long? GetTicks(object item, ChartClock clock) => getter(Cast<TItem>(item)) is { } value ? value.UtcTicks : null;
}
