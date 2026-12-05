using CoffeeLoyaltyBot.App.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CoffeeLoyaltyBot.UnitTests.Options;

public sealed class OptionsServiceCollectionExtensionsTests
{
    [Fact]
    public void AddAppOptions_KnownTimeZone_BindsCafeOptions()
    {
        using var services = BuildServices(new() { ["Cafe:TimeZone"] = "Europe/Moscow" });

        var options = services.GetRequiredService<IOptions<CafeOptions>>().Value;

        options.TimeZone.ShouldBe("Europe/Moscow");
    }

    [Fact]
    public void AddAppOptions_MissingTimeZone_FailsStartupValidationNamingTheField()
    {
        using var services = BuildServices([]);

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

    // What the host runs before starting: every option registered with ValidateOnStart is validated.
    private static Action ValidateOnStart(ServiceProvider services) =>
        () => services.GetRequiredService<IStartupValidator>().Validate();

    private static ServiceProvider BuildServices(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        return new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddAppOptions()
            .BuildServiceProvider();
    }
}
