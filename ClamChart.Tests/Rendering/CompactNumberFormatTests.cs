namespace ClamChart.Tests.Rendering;

public sealed class CompactNumberFormatTests
{
    [Theory]
    [InlineData(0d, "0")]
    [InlineData(0.25, "0.25")]
    [InlineData(-12.5, "-12.5")]
    [InlineData(1284d, "1,284")]
    [InlineData(1234.567, "1,234.57")]
    [InlineData(1.005, "1.01")]
    [InlineData(2.675, "2.68")]
    [InlineData(-2.675, "-2.68")]
    [InlineData(9999d, "9,999")]
    [InlineData(9999.995, "10,000")]
    [InlineData(10000d, "10K")]
    [InlineData(12900d, "12.9K")]
    [InlineData(-12900d, "-12.9K")]
    [InlineData(12350d, "12.4K")]
    [InlineData(-12350d, "-12.4K")]
    [InlineData(99999d, "100K")]
    [InlineData(125000d, "125K")]
    [InlineData(999950d, "1M")]
    [InlineData(1005000d, "1.01M")]
    [InlineData(4200000d, "4.2M")]
    [InlineData(1250000000d, "1.25B")]
    [InlineData(3.5e12, "3.5T")]
    [InlineData(1e15, "1,000T")]
    public void LargeValuesAreShortenedWithThreeSignificantDigits(double value, string expected)
    {
        // Act & Assert
        Assert.Equal(expected, CompactNumberFormat.Format(value, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(0.004, "0.004")]
    [InlineData(0.003, "0.003")]
    [InlineData(0.0123, "0.0123")]
    [InlineData(0.456, "0.456")]
    [InlineData(0.125, "0.125")]
    [InlineData(0.12345, "0.123")]
    [InlineData(-0.0123, "-0.0123")]
    [InlineData(0.0004565, "0.000457")]
    [InlineData(0.9996, "1")]
    [InlineData(0.000001, "0.000001")]
    [InlineData(0.0000012345, "0.00000123")]
    public void ValuesBelowOneKeepThreeSignificantDigits(double value, string expected)
    {
        // Act & Assert
        Assert.Equal(expected, CompactNumberFormat.Format(value, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(1.23e-7, "1.23e-7")]
    [InlineData(-1.235e-7, "-1.24e-7")]
    [InlineData(1.225e-7, "1.23e-7")]
    [InlineData(1e-7, "1e-7")]
    [InlineData(9.996e-7, "1e-6")]
    [InlineData(5e-324, "5e-324")]
    public void ValuesBelowAMillionthUseAnExponent(double value, string expected)
    {
        // Act & Assert
        Assert.Equal(expected, CompactNumberFormat.Format(value, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(0.000001, "1e-6")]
    [InlineData(-0.0000015, "-1.5e-6")]
    [InlineData(0.000012, "1.2e-5")]
    [InlineData(0.001, "1e-3")]
    [InlineData(1d, "1e0")]
    [InlineData(12900d, "1.29e4")]
    [InlineData(2e-7, "2e-7")]
    [InlineData(0d, "0")]
    public void ValuesOfAnAxisWithATickBelowAMillionthAllUseAnExponent(double value, string expected)
    {
        // Act & Assert
        Assert.Equal(expected, CompactNumberFormat.Format(value, true, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(5e-7, true)]
    [InlineData(-5e-7, true)]
    [InlineData(0.000001, false)]
    [InlineData(0d, false)]
    [InlineData(Double.NaN, false)]
    public void OnlyANonZeroValueBelowAMillionthNeedsAnExponent(double value, bool expected)
    {
        // Act & Assert
        Assert.Equal(expected, CompactNumberFormat.NeedsExponent(value));
    }

    [Theory]
    [InlineData(1234567880, 20, "1.23456788B")]
    [InlineData(1234567900, 20, "1.2345679B")]
    [InlineData(20.002, 0.002, "20.002")]
    [InlineData(20.01, 0.002, "20.01")]
    [InlineData(0.002, 0.002, "0.002")]
    [InlineData(999500, 500, "999.5K")]
    [InlineData(102500000, 2500000, "102.5M")]
    [InlineData(-1500000, 500000, "-1.5M")]
    [InlineData(20.003666666666667, 0.0026666666666666666, "20.004")]
    [InlineData(0.36666666666666664, 0.26666666666666666, "0.37")]
    public void ValuesOfAnAxisKeepTheDecimalsOfTheirStep(double value, double step, string expected)
    {
        // Act & Assert
        Assert.Equal(expected, CompactNumberFormat.Format(value, step, false, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(1e-18, 1e-18, "1e-18")]
    [InlineData(-5e-16, 1e-16, "-5e-16")]
    [InlineData(1.23456e-7, 1.23456e-7, "1.23e-7")]
    [InlineData(1.002e-7, 2e-10, "1.002e-7")]
    [InlineData(9.9996e-7, 1e-10, "1e-6")]
    [InlineData(0, 1e-16, "0")]
    public void ValuesOfAnAxisBelowAMillionthUseAnExponentWithTheDecimalsOfTheirStep(double value, double step, string expected)
    {
        // Act & Assert
        Assert.Equal(expected, CompactNumberFormat.Format(value, step, false, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(0.0000015, 5e-7, "1.5e-6")]
    [InlineData(0.000012, 2e-7, "1.2e-5")]
    [InlineData(1, 0.1, "1e0")]
    [InlineData(0, 2e-7, "0")]
    public void ValuesOfAnAxisWithATickBelowAMillionthUseAnExponentWithTheDecimalsOfTheirStep(double value, double step, string expected)
    {
        // Act & Assert
        Assert.Equal(expected, CompactNumberFormat.Format(value, step, true, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(0.0012345, 0.0011111, "0.00123")]
    [InlineData(-0.0045678, 0.0011111, "-0.00457")]
    [InlineData(0.33333333333333331, 0.33333333333333331, "0.333")]
    [InlineData(0.49875, 0.00125, "0.49875")]
    [InlineData(20.003666666666667, 0.0026666666666666666, "20.004")]
    [InlineData(0, 0.0011111, "0")]
    public void ValuesOfAScaleBelowOneKeepThreeSignificantDigitsAndTheDecimalsOfTheirStep(double value, double step, string expected)
    {
        // Act & Assert
        Assert.Equal(expected, CompactNumberFormat.FormatScale(value, step, false, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-25, 25)]
    [InlineData(0.75, 0.25)]
    [InlineData(12500, 2500)]
    [InlineData(1500000, 500000)]
    [InlineData(2e9, 5e8)]
    [InlineData(66.666666666666671, 33.333333333333336)]
    public void ValuesOfAnAxisWithAnOrdinaryStepAreWrittenAsWithoutIt(double value, double step)
    {
        // Act & Assert
        Assert.Equal(CompactNumberFormat.Format(value, CultureInfo.InvariantCulture), CompactNumberFormat.Format(value, step, false, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void SeparatorsFollowTheCulture()
    {
        // Arrange
        var culture = CultureInfo.GetCultureInfo("de-DE");

        // Act & Assert
        Assert.Equal("1.284", CompactNumberFormat.Format(1284, culture));
        Assert.Equal("0,25", CompactNumberFormat.Format(0.25, culture));
        Assert.Equal("0,0123", CompactNumberFormat.Format(0.0123, culture));
        Assert.Equal("1,23e-7", CompactNumberFormat.Format(1.23e-7, culture));
        Assert.Equal("12,9K", CompactNumberFormat.Format(12900, culture));
    }

    [Fact]
    public void NonFiniteValuesUseTheCultureText()
    {
        // Act & Assert
        Assert.Equal(Double.NaN.ToString(CultureInfo.InvariantCulture), CompactNumberFormat.Format(Double.NaN, CultureInfo.InvariantCulture));
        Assert.Equal(Double.PositiveInfinity.ToString(CultureInfo.InvariantCulture), CompactNumberFormat.Format(Double.PositiveInfinity, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(-0.125)]
    [InlineData(-0.0004565)]
    [InlineData(-1.235e-7)]
    [InlineData(1284d)]
    [InlineData(-2.675)]
    [InlineData(-12900d)]
    [InlineData(-12350d)]
    [InlineData(999950d)]
    [InlineData(3.5e12)]
    [InlineData(Double.NaN)]
    public void FormattingIntoABufferMatchesTheText(double value)
    {
        // Arrange
        var culture = CultureInfo.GetCultureInfo("de-DE");
        Span<char> buffer = stackalloc char[32];

        // Act
        var formatted = CompactNumberFormat.TryFormat(value, buffer, culture, out var written);

        // Assert
        Assert.True(formatted);
        Assert.Equal(CompactNumberFormat.Format(value, culture), buffer[..written].ToString());
    }

    [Fact]
    public void FormattingIntoAShortBufferFails()
    {
        // Arrange
        Span<char> buffer = stackalloc char[3];

        // Act & Assert
        Assert.False(CompactNumberFormat.TryFormat(12900, buffer, CultureInfo.InvariantCulture, out _));
        Assert.False(CompactNumberFormat.TryFormat(1284, buffer, CultureInfo.InvariantCulture, out _));
        Assert.False(CompactNumberFormat.TryFormat(1.23e-7, buffer, CultureInfo.InvariantCulture, out _));
        Assert.False(CompactNumberFormat.TryFormat(1.23e-7, stackalloc char[4], CultureInfo.InvariantCulture, out _));
        Assert.False(CompactNumberFormat.TryFormat(1.23e-7, stackalloc char[5], CultureInfo.InvariantCulture, out _));
    }
}
