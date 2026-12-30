namespace ClamChart.Rendering;

using SkiaSharp;

internal sealed class GradientEntry
{
    public SKShader? Shader { get; set; }

    public SKColor Color { get; set; }

    public float From { get; set; }

    public float Origin { get; set; }

    public float To { get; set; }

    public bool Horizontal { get; set; }

    public double Tail { get; set; }

    public int Frame { get; set; }

    public SKShader Update(SKColor color, float from, float origin, float to, bool horizontal, double tail = 0)
    {
        if ((Shader is null) || (Color != color) || !From.Equals(from) || !Origin.Equals(origin) || !To.Equals(to) || (Horizontal != horizontal) || !Tail.Equals(tail))
        {
            Shader?.Dispose();
            Color = color;
            From = from;
            Origin = origin;
            To = to;
            Horizontal = horizontal;
            Tail = tail;
            Shader = Create(color, from, origin, to, horizontal, ChartColor.Fade(color, tail));
        }

        return Shader;
    }

    private static SKShader Create(SKColor color, float from, float origin, float to, bool horizontal, SKColor fade)
    {
        var start = LinePathBuilder.ToPoint(0, from, horizontal);
        var end = LinePathBuilder.ToPoint(0, to, horizontal);
        if (origin.Equals(to))
        {
            return SKShader.CreateLinearGradient(start, end, [color, fade], SKShaderTileMode.Clamp);
        }

        if (origin.Equals(from))
        {
            return SKShader.CreateLinearGradient(start, end, [fade, color], SKShaderTileMode.Clamp);
        }

        return SKShader.CreateLinearGradient(start, end, [color, fade, color], [0, (origin - from) / (to - from), 1], SKShaderTileMode.Clamp);
    }
}
