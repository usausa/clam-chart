namespace ClamChart.Rendering;

using System.Globalization;

internal static class CompactNumberFormat
{
    private const double CompactThreshold = 10000;

    private const double ExponentThreshold = 1e-6;

    private const int SmallSignificantDigits = 3;

    private const int ExponentDigits = 2;

    private const int PlainDigits = 2;

    private const int ExponentLength = 64;

    private const string ZeroFormat = "0";

    private const string SmallFormat = "0.#########";

    private const string MantissaFormat = "0.##";

    private const string PlainFormat = "#,0.##";

    private static readonly string[] Suffixes = ["K", "M", "B", "T"];

    public static string Format(double value, IFormatProvider provider)
    {
        if (!Double.IsFinite(value))
        {
            return value.ToString(provider);
        }

        if (IsExponent(value))
        {
            Span<char> buffer = stackalloc char[ExponentLength];
            return TryFormatExponent(value, buffer, provider, out var length) ? buffer[..length].ToString() : value.ToString(provider);
        }

        var (number, format, suffix) = Resolve(value);
        var text = number.ToString(format, provider);
        return suffix is null ? text : String.Concat(text, suffix);
    }

    public static bool TryFormat(double value, Span<char> destination, IFormatProvider provider, out int written)
    {
        if (!Double.IsFinite(value))
        {
            return value.TryFormat(destination, out written, default, provider);
        }

        if (IsExponent(value))
        {
            return TryFormatExponent(value, destination, provider, out written);
        }

        var (number, format, suffix) = Resolve(value);
        if (!number.TryFormat(destination, out written, format, provider))
        {
            return false;
        }

        if (suffix is null)
        {
            return true;
        }

        if (!suffix.AsSpan().TryCopyTo(destination[written..]))
        {
            written = 0;
            return false;
        }

        written += suffix.Length;
        return true;
    }

    private static bool IsExponent(double value)
    {
        var magnitude = Math.Abs(value);
        return (magnitude > 0) && (magnitude < ExponentThreshold);
    }

    private static bool TryFormatExponent(double value, Span<char> destination, IFormatProvider provider, out int written)
    {
        written = 0;
        Span<char> text = stackalloc char[ExponentLength];
        if (!Math.Abs(value).TryFormat(text, out var length, "R", CultureInfo.InvariantCulture))
        {
            return false;
        }

        var mark = text[..length].IndexOf('E');
        var mantissa = Math.Round(Decimal.Parse(text[..mark], NumberStyles.Float, CultureInfo.InvariantCulture), ExponentDigits, MidpointRounding.AwayFromZero);
        var exponent = Int32.Parse(text[(mark + 1)..length], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        if (mantissa >= 10)
        {
            mantissa /= 10;
            exponent++;
        }

        if (!(value < 0 ? -mantissa : mantissa).TryFormat(destination, out var number, MantissaFormat, provider) || (number >= destination.Length) || !exponent.TryFormat(destination[(number + 1)..], out var digits, default, CultureInfo.InvariantCulture))
        {
            return false;
        }

        destination[number] = 'e';
        written = number + 1 + digits;
        return true;
    }

    private static (double Number, string Format, string? Suffix) Resolve(double value)
    {
        var magnitude = Math.Abs(value);
        if (!(magnitude > 0))
        {
            return (0, ZeroFormat, null);
        }

        if (magnitude < 1)
        {
            var small = RoundExactly(magnitude, SmallSignificantDigits - 1 - (int)Math.Floor(Math.Log10(magnitude)));
            return (value < 0 ? -small : small, SmallFormat, null);
        }

        if (magnitude < CompactThreshold)
        {
            var plain = RoundExactly(magnitude, PlainDigits);
            return (value < 0 ? -plain : plain, PlainFormat, null);
        }

        var unit = 0;
        var scaled = magnitude / 1000;
        while ((scaled >= 1000) && (unit < Suffixes.Length - 1))
        {
            scaled /= 1000;
            unit++;
        }

        var rounded = Round(scaled);
        if ((rounded >= 1000) && (unit < Suffixes.Length - 1))
        {
            unit++;
            rounded = Round(rounded / 1000);
        }

        return (value < 0 ? -rounded : rounded, rounded >= 100 ? "#,0" : "0.##", Suffixes[unit]);
    }

    private static double Round(double value) =>
        RoundExactly(value, value >= 100 ? 0 : value >= 10 ? 1 : 2);

    private static double RoundExactly(double value, int digits)
    {
        Span<char> text = stackalloc char[ExponentLength];
        return value.TryFormat(text, out var written, "R", CultureInfo.InvariantCulture) && Decimal.TryParse(text[..written], NumberStyles.Float, CultureInfo.InvariantCulture, out var exact)
            ? (double)Math.Round(exact, digits, MidpointRounding.AwayFromZero)
            : Math.Round(value, digits, MidpointRounding.AwayFromZero);
    }
}
