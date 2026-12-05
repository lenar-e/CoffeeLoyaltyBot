
namespace CoffeeLoyaltyBot.App.Options;

public static class OptionsServiceCollectionExtensions
{
    /// <summary>
    /// Binds the configuration sections to typed options and validates them when the application starts
    /// (ADR-021): with a missing or invalid value the application does not start and says what is wrong.
    /// </summary>
    public static IServiceCollection AddAppOptions(this IServiceCollection services)
    {
        services.AddOptions<CafeOptions>()
            .BindConfiguration(CafeOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                options => string.IsNullOrEmpty(options.TimeZone) || IsKnownTimeZone(options.TimeZone),
                $"{CafeOptions.SectionName}:{nameof(CafeOptions.TimeZone)} must be a known IANA time zone id, "
                + "for example Europe/Moscow.")
            .ValidateOnStart();

        services.AddOptions<TelegramOptions>()
            .BindConfiguration(TelegramOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    // An empty value is reported by [Required]; here only unknown ids fail.
    private static bool IsKnownTimeZone(string timeZoneId) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _);
}
