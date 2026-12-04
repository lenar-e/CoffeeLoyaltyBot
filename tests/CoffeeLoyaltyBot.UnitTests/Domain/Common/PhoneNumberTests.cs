using CoffeeLoyaltyBot.Domain.Common;

namespace CoffeeLoyaltyBot.UnitTests.Domain.Common;

public sealed class PhoneNumberTests
{
    [Theory]
    [InlineData("+79991234567")]
    [InlineData("+7 (999) 123-45-67")]
    [InlineData("89991234567")]
    [InlineData("8 999 123 45 67")]
    [InlineData("79991234567")]
    [InlineData("9991234567")]
    [InlineData("  +7 999 123-45-67  ")]
    public void Parse_RussianNumberInAnyFormat_NormalizesToE164(string input)
    {
        var phone = PhoneNumber.Parse(input);

        phone.Value.ShouldBe("+79991234567");
    }

    [Theory]
    [InlineData("+375 29 123-45-67", "+375291234567")]
    [InlineData("+7 701 123 4567", "+77011234567")]
    public void Parse_ForeignNumberWithCountryCode_KeepsCountryCode(string input, string expected)
    {
        var phone = PhoneNumber.Parse(input);

        phone.Value.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a phone")]
    [InlineData("123")]
    [InlineData("+7 999 123")]
    [InlineData("+7 999 123 45 67 89")]
    public void TryParse_InvalidInput_ReturnsFalse(string? input)
    {
        var parsed = PhoneNumber.TryParse(input, out var phone);

        parsed.ShouldBeFalse();
        phone.ShouldBeNull();
    }

    [Fact]
    public void Parse_InvalidInput_ThrowsFormatExceptionWithoutInputInMessage()
    {
        const string input = "+7 999 123";

        var exception = Should.Throw<FormatException>(() => PhoneNumber.Parse(input));

        exception.Message.ShouldNotContain("999");
    }

    [Theory]
    [InlineData("+79991234567", "+7******4567")]
    [InlineData("+375291234567", "+375*****4567")]
    public void Masked_ValidNumber_KeepsCountryCodeAndLastFourDigits(string input, string expected)
    {
        var phone = PhoneNumber.Parse(input);

        phone.Masked().ShouldBe(expected);
    }

    [Fact]
    public void ToString_ValidNumber_ReturnsMaskedNumber()
    {
        var phone = PhoneNumber.Parse("+79991234567");

        phone.ToString().ShouldBe("+7******4567");
        $"{phone}".ShouldNotContain("999123");
    }

    [Fact]
    public void Equals_SameNumberInDifferentFormats_AreEqual()
    {
        var first = PhoneNumber.Parse("8 (999) 123-45-67");
        var second = PhoneNumber.Parse("+79991234567");

        first.ShouldBe(second);
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }
}
