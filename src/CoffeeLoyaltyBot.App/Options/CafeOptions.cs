using System.ComponentModel.DataAnnotations;

namespace CoffeeLoyaltyBot.App.Options;

/// <summary>Settings of the coffee shop (configuration section <c>Cafe</c>).</summary>
/// <remarks>
/// Other fields from ARCHITECTURE.md, section 10.3 (owner, alerts chat, legal pages) are added
/// together with the features that use them.
/// </remarks>
public sealed class CafeOptions
{
    public const string SectionName = "Cafe";

    /// <summary>
    /// IANA time zone id of the coffee shop, for example <c>Europe/Moscow</c>.
    /// Quiet hours, the cafe day and schedules are calculated in this zone.
    /// </summary>
    [Required]
    public string TimeZone { get; init; } = string.Empty;
}
