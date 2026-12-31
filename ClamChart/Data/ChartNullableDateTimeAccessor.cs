namespace ClamChart.Data;

internal sealed class ChartNullableDateTimeAccessor<TItem>(Func<TItem, DateTime?> getter) : ChartAccessor
    where TItem : class
{
    public override ChartValueKind Kind => ChartValueKind.Time;

    public override Type ItemType => typeof(TItem);

    public override Type ValueType => typeof(DateTime?);

    public override double GetTime(object? item, ChartClock clock) => item is null ? Double.NaN : GetTicks(item, clock) ?? Double.NaN;

    public override long? GetTicks(object item, ChartClock clock) => getter(Cast<TItem>(item)) is { } value ? clock.ToUtcTicks(value) : null;
}
