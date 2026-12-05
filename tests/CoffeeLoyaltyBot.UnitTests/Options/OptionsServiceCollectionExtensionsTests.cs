using CoffeeLoyaltyBot.App.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CoffeeLoyaltyBot.UnitTests.Options;

public sealed class OptionsServiceCollectionExtensionsTests
{
    // A complete valid configuration; each test breaks exactly one value.
    // The token is a made-up value in the Bot API format, not a real one.
    private static readonly Dictionary<string, string?> _validSettings = new()
    {
        ["Cafe:TimeZone"] = "Europe/Moscow",
        ["Telegram:BotToken"] = "123456:TEST-token_for-unit-tests",
    };

    [Fact]
    public void AddAppOptions_ValidConfiguration_BindsAllSections()
    {
        using var services = BuildServices(new() { ["Telegram:ApiBaseUrl"] = "https://relay.example.com" });

        services.GetRequiredService<IOptions<CafeOptions>>().Value.TimeZone.ShouldBe("Europe/Moscow");
        var telegram = services.GetRequiredService<IOptions<TelegramOptions>>().Value;
        telegram.BotToken.ShouldBe("123456:TEST-token_for-unit-tests");
        telegram.ApiBaseUrl.ShouldBe("https://relay.example.com");
    }

    [Fact]
    public void AddAppOptions_ApiBaseUrlNotSet_UsesOfficialApi()
    {
        using var services = BuildServices([]);

        ValidateOnStart(services).ShouldNotThrow();
        services.GetRequiredService<IOptions<TelegramOptions>>().Value.ApiBaseUrl.ShouldBeNull();
    }

    [Fact]
    public void AddAppOptions_MissingTimeZone_FailsStartupValidationNamingTheField()
    {
        using var services = BuildServices(new() { ["Cafe:TimeZone"] = null });

        var exception = Should.Throw<OptionsValidationException>(ValidateOnStart(services));

        exception.Failures.ShouldHaveSingleItem().ShouldContain("TimeZone");
    }

    [Theory]
    [InlineData("Europe/Moskow")]
    [InlineData("MSK")]
    public void AddAppOptions_UnknownTimeZone_FailsStartupValidation(string timeZone)
    {
        using var services = BuildServices(new() { ["Cafe:TimeZone"] = timeZone });

        var exception = Should.Throw<OptionsValidationException>(ValidateOnStart(services));

        exception.Failures.ShouldHaveSingleItem().ShouldContain("Cafe:TimeZone must be a known IANA time zone id");
    }

    [Fact]
    public void AddAppOptions_MissingBotToken_FailsStartupValidationNamingTheField()
    {
        using var services = BuildServices(new() { ["Telegram:BotToken"] = null });

        var exception = Should.Throw<OptionsValidationException>(ValidateOnStart(services));

        exception.Failures.ShouldHaveSingleItem().ShouldContain("BotToken");
    }

    [Fact]
    public void AddAppOptions_MalformedBotToken_FailsWithoutRevealingTheValue()
    {
        const string malformed = "not-a-token secret-part";
        using var services = BuildServices(new() { ["Telegram:BotToken"] = malformed });

        var exception = Should.Throw<OptionsValidationException>(ValidateOnStart(services));

        var failure = exception.Failures.ShouldHaveSingleItem();
        failure.ShouldContain("Telegram:BotToken has an invalid format");
        failure.ShouldNotContain("secret-part");
    }

    [Fact]
    public void AddAppOptions_ApiBaseUrlNotAUrl_FailsStartupValidation()
    {
        using var services = BuildServices(new() { ["Telegram:ApiBaseUrl"] = "relay.example.com" });

        var exception = Should.Throw<OptionsValidationException>(ValidateOnStart(services));

        exception.Failures.ShouldHaveSingleItem().ShouldContain("ApiBaseUrl");
    }

    // What the host runs before starting: every option registered with ValidateOnStart is validated.
    private static Action ValidateOnStart(ServiceProvider services) =>
        () => services.GetRequiredService<IStartupValidator>().Validate();

    // Overrides replace values of the valid configuration; null removes the key.
    private static ServiceProvider BuildServices(Dictionary<string, string?> overrides)
    {
        var settings = new Dictionary<string, string?>(_validSettings);
        foreach (var (key, value) in overrides)
        {
            if (value is null)
            {
                settings.Remove(key);
            }
            else
            {
                settings[key] = value;
            }
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        return new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddAppOptions()
            .BuildServiceProvider();
    }
}
