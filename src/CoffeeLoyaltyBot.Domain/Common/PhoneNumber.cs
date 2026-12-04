using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using PhoneNumbers;

namespace CoffeeLoyaltyBot.Domain.Common;

/// <summary>
/// A valid phone number normalized to E.164 (for example <c>+79991234567</c>).
/// It can only be created through <see cref="Parse"/> or <see cref="TryParse"/>,
/// so code that receives a <see cref="PhoneNumber"/> never sees a raw, unnormalized phone.
/// </summary>
/// <remarks>
/// <see cref="ToString"/> returns the masked number to keep personal data out of logs.
/// Use <see cref="Value"/> explicitly where the full number is required (database, Quick Resto).
/// </remarks>
[DebuggerDisplay("{Value}")]
public sealed record PhoneNumber
{
    // Numbers written without a country code ("8999...", "999...") are treated as Russian.
    private const string DefaultRegion = "RU";
    private const int VisibleTrailingDigits = 4;

    private static readonly PhoneNumberUtil _util = PhoneNumberUtil.GetInstance();

    private readonly int _countryCode;

    private PhoneNumber(string value, int countryCode)
    {
        Value = value;
        _countryCode = countryCode;
    }

    /// <summary>The number in E.164 format.</summary>
    public string Value { get; }

    /// <summary>Parses and normalizes a phone number.</summary>
    /// <exception cref="FormatException">The input is not a valid phone number.</exception>
    public static PhoneNumber Parse(string? input) =>
        TryParse(input, out var phone)
            ? phone
            // The input is deliberately not included: exception messages end up in logs.
            : throw new FormatException("The value is not a valid phone number.");

    /// <summary>Tries to parse and normalize a phone number.</summary>
    public static bool TryParse(string? input, [NotNullWhen(true)] out PhoneNumber? phone)
    {
        phone = null;

        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        PhoneNumbers.PhoneNumber parsed;
        try
        {
            parsed = _util.Parse(input, DefaultRegion);
        }
        catch (NumberParseException)
        {
            return false;
        }

        if (!_util.IsValidNumber(parsed))
        {
            return false;
        }

        phone = new PhoneNumber(_util.Format(parsed, PhoneNumberFormat.E164), parsed.CountryCode);
        return true;
    }

    /// <summary>
    /// The number with the country code and the last four digits visible, for logs:
    /// <c>+79991234567</c> becomes <c>+7******4567</c>.
    /// </summary>
    public string Masked()
    {
        var prefix = "+" + _countryCode.ToString(CultureInfo.InvariantCulture);
        var national = Value[prefix.Length..];
        var visible = Math.Min(VisibleTrailingDigits, national.Length);

        return prefix + new string('*', national.Length - visible) + national[^visible..];
    }

    public override string ToString() => Masked();
}
