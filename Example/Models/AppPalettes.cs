namespace Example.Models;

public static class AppPalettes
{
    public static IReadOnlyList<Color> Material { get; } = Array.AsReadOnly<Color>(
    [
        Color.FromArgb("#42A5F5"),
        Color.FromArgb("#66BB6A"),
        Color.FromArgb("#FFCA28"),
        Color.FromArgb("#EC407A"),
        Color.FromArgb("#26C6DA"),
        Color.FromArgb("#7E57C2"),
        Color.FromArgb("#FF7043"),
        Color.FromArgb("#26A69A")
    ]);

    public static IReadOnlyList<Color> MonitorBlue { get; } = Array.AsReadOnly<Color>(
    [
        ChartPalettes.BlueShadesDark[9],
        ChartPalettes.BlueShadesDark[3],
        ChartPalettes.BlueShadesDark[2],
        ChartPalettes.BlueShadesDark[8]
    ]);

    public static IReadOnlyList<Color> MonitorRed { get; } = Array.AsReadOnly<Color>(
    [
        ChartPalettes.RedShadesDark[9],
        ChartPalettes.RedShadesDark[3],
        ChartPalettes.RedShadesDark[2],
        ChartPalettes.RedShadesDark[6]
    ]);

    public static IReadOnlyList<Color> BlueScale { get; } = Array.AsReadOnly<Color>(
    [
        Color.FromArgb("#1A3274D9"),
        Color.FromArgb("#3274D9")
    ]);
}
