namespace ClamChart.Layout;

internal static class CenterTextFit
{
    public static (double X, double Top, double Extent) Place(double width, double height, double centerX, double centerY, ChartRect area)
    {
        var x = Math.Clamp(centerX, area.X + (width / 2), Math.Max(area.X + (width / 2), area.Right - (width / 2)));
        var top = Math.Clamp(centerY - (height / 2), area.Y, Math.Max(area.Y, area.Bottom - height));
        var side = Math.Abs(x - centerX) + (width / 2);
        var reach = Math.Max(Math.Abs(top - centerY), Math.Abs(top + height - centerY));
        return (x, top, Math.Sqrt((side * side) + (reach * reach)));
    }
}
