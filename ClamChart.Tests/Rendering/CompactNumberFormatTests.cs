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
