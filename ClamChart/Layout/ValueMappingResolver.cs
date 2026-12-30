namespace ClamChart.Layout;

using System.Globalization;

internal static class ValueMappingResolver
{
    public static readonly ChartThreshold[] NoThresholds = [];

    public static readonly ChartValueMapping[] NoMappings = [];

    public static ChartValueMapping? Find(IList<ChartValueMapping> mappings, double value)
    {
        if (!Double.IsFinite(value))
        {
            return null;
        }

        // ReSharper disable once ForCanBeConvertedToForeach
        for (var i = 0; i < mappings.Count; i++)
        {
            var mapping = mappings[i];
            if (ToNumber(mapping.Value).Equals(value))
            {
                return mapping;
            }
        }

        return null;
    }

    public static bool HasTone(ChartValueMapping? mapping) =>
        (mapping is not null) && ((mapping.Color is not null) || (mapping.Level != ChartThresholdLevel.None));

    public static Color? GetColor(ChartValueMapping? mapping, ChartStyle style) =>
        mapping is null ? null : mapping.Color ?? ThresholdResolver.GetLevelColor(mapping.Level, style);

    private static double ToNumber(object? value) => value switch
    {
        string text => Double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : Double.NaN,
        byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal => Convert.ToDouble(value, CultureInfo.InvariantCulture),
        _ => Double.NaN
    };
}
