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

    private const int MaxStepDigits = 15;

    private const int StepSignificantDigits = 3;

    private const double StepNoise = 1e-9;

    private const string ZeroFormat = "0";

    private const string SmallFormat = "0.#########";

    private const string PlainFormat = "#,0.##";

    private static readonly string[] Suffixes = ["K", "M", "B", "T"];

    private static readonly string[] StepFormats = CreateStepFormats();

    public static string Format(double value, IFormatProvider provider) => Format(value, false, provider);

    public static string Format(double value, bool exponent, IFormatProvider provider)
    {
        if (!Double.IsFinite(value))
        {
            return value.ToString(provider);
        }

        var magnitude = Math.Abs(value);
        if ((magnitude > 0) && (exponent || (magnitude < ExponentThreshold)))
        {
            Span<char> buffer = stackalloc char[ExponentLength];
            return TryFormatExponent(value, Double.NaN, buffer, provider, out var length) ? buffer[..length].ToString() : value.ToString(provider);
        }

        var (number, format, suffix) = Resolve(value);
        var text = number.ToString(format, provider);
        return suffix is null ? text : String.Concat(text, suffix);
    }

    public static string Format(double value, double step, bool exponent, IFormatProvider provider) => Format(value, step, exponent, 0, provider);

    public static string FormatScale(double value, double step, bool exponent, IFormatProvider provider)
    {
        var magnitude = Math.Abs(value);
        return Format(value, step, exponent, (magnitude > 0) && (magnitude < 1) ? GetSmallDigits(magnitude) : 0, provider);
    }

    public static bool TryFormat(double value, Span<char> destination, IFormatProvider provider, out int written)
    {
        if (!Double.IsFinite(value))
        {
            return value.TryFormat(destination, out written, default, provider);
        }

        if (NeedsExponent(value))
        {
            return TryFormatExponent(value, Double.NaN, destination, provider, out written);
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

    public static bool NeedsExponent(double value)
    {
        var magnitude = Math.Abs(value);
        return (magnitude > 0) && (magnitude < ExponentThreshold);
    }

    private static bool TryFormatExponent(double value, double step, Span<char> destination, IFormatProvider provider, out int written)
    {
        written = 0;
        Span<char> text = stackalloc char[ExponentLength];
        if (!Math.Abs(value).TryFormat(text, out var length, "R", CultureInfo.InvariantCulture))
        {
            return false;
        }

        var mark = text[..length].IndexOf('E');
        var mantissa = Decimal.Parse(text[..(mark < 0 ? length : mark)], NumberStyles.Float, CultureInfo.InvariantCulture);
        var exponent = mark < 0 ? 0 : Int32.Parse(text[(mark + 1)..length], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        while (mantissa >= 10)
        {
            mantissa /= 10;
            exponent++;
        }

        while (mantissa < 1)
        {
            mantissa *= 10;
            exponent--;
        }

        var places = step > 0 ? Math.Max(ExponentDigits, GetDigits(step / Math.Pow(10, exponent))) : ExponentDigits;
        mantissa = Math.Round(mantissa, places, MidpointRounding.AwayFromZero);
        if (mantissa >= 10)
        {
            mantissa /= 10;
            exponent++;
        }

        if (!(value < 0 ? -mantissa : mantissa).TryFormat(destination, out var number, StepFormats[places], provider) || (number >= destination.Length) || !exponent.TryFormat(destination[(number + 1)..], out var digits, default, CultureInfo.InvariantCulture))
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
            var small = RoundExactly(magnitude, GetSmallDigits(magnitude));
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

    private static string Format(double value, double step, bool exponent, int minimumDigits, IFormatProvider provider)
    {
        if (!Double.IsFinite(value) || !Double.IsFinite(step) || !(step > 0))
        {
            return Format(value, exponent, provider);
        }

        var magnitude = Math.Abs(value);
        if ((magnitude > 0) && (exponent || (magnitude < ExponentThreshold)))
        {
            Span<char> buffer = stackalloc char[ExponentLength];
            return TryFormatExponent(value, step, buffer, provider, out var length) ? buffer[..length].ToString() : value.ToString(provider);
        }

        var (number, format, suffix) = Resolve(value, step, minimumDigits);
        var text = number.ToString(format, provider);
        return suffix is null ? text : String.Concat(text, suffix);
    }

    private static (double Number, string Format, string? Suffix) Resolve(double value, double step, int minimumDigits)
    {
        var magnitude = Math.Abs(value);
        if (magnitude < CompactThreshold)
        {
            var digits = Math.Max(Math.Max(PlainDigits, minimumDigits), GetDigits(step));
            var plain = RoundExactly(magnitude, digits);
            return ((value < 0) && (plain > 0) ? -plain : plain, StepFormats[digits], null);
        }

        var unit = 0;
        var size = 1000d;
        var scaled = magnitude / 1000;
        while ((scaled >= 1000) && (unit < Suffixes.Length - 1))
        {
            scaled /= 1000;
            size *= 1000;
            unit++;
        }

        var places = Math.Max(GetUnitDigits(scaled), GetDigits(step / size));
        var rounded = RoundExactly(scaled, places);
        if ((rounded >= 1000) && (unit < Suffixes.Length - 1))
        {
            unit++;
            size *= 1000;
            var carried = rounded / 1000;
            places = Math.Max(GetUnitDigits(carried), GetDigits(step / size));
            rounded = RoundExactly(carried, places);
        }

        return (value < 0 ? -rounded : rounded, StepFormats[places], Suffixes[unit]);
    }

    private static int GetDigits(double step)
    {
        var lead = (int)Math.Clamp(Math.Ceiling(-Math.Log10(step)), -MaxStepDigits, MaxStepDigits);
        var limit = Math.Clamp(lead + StepSignificantDigits, 0, MaxStepDigits);
        var scaled = step;
        for (var digits = 0; digits <= limit; digits++)
        {
            if (Math.Abs(scaled - Math.Round(scaled)) <= scaled * StepNoise)
            {
                return digits;
            }

            scaled *= 10;
        }

        return Math.Clamp(lead, 0, MaxStepDigits);
    }

    private static int GetSmallDigits(double magnitude) => SmallSignificantDigits - 1 - (int)Math.Floor(Math.Log10(magnitude));

    private static string[] CreateStepFormats()
    {
        var formats = new string[MaxStepDigits + 1];
        for (var i = 0; i < formats.Length; i++)
        {
            formats[i] = i == 0 ? "#,0" : "#,0." + new string('#', i);
        }

        return formats;
    }

    private static double Round(double value) => RoundExactly(value, GetUnitDigits(value));

    private static int GetUnitDigits(double value) => value >= 100 ? 0 : value >= 10 ? 1 : 2;

    private static double RoundExactly(double value, int digits)
    {
        Span<char> text = stackalloc char[ExponentLength];
        return value.TryFormat(text, out var written, "R", CultureInfo.InvariantCulture) && Decimal.TryParse(text[..written], NumberStyles.Float, CultureInfo.InvariantCulture, out var exact)
            ? (double)Math.Round(exact, digits, MidpointRounding.AwayFromZero)
            : Math.Round(value, digits, MidpointRounding.AwayFromZero);
    }
}
