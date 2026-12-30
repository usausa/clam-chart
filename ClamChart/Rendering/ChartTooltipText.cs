namespace ClamChart.Rendering;

internal readonly record struct ChartTooltipText(string? Text, string? Name = null, string? Value = null)
{
    public static ChartTooltipText Create(string? name, string value) =>
        String.IsNullOrEmpty(name) ? new ChartTooltipText(value) : new ChartTooltipText(name + " " + value, name, value);
}
