using CoffeeLoyaltyBot.App.Telegram;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;

namespace CoffeeLoyaltyBot.IntegrationTests.Infrastructure;

/// <summary>The whole application in memory against the test container, without calls to Telegram.</summary>
internal static class TestApplication
{
    public static WebApplicationFactory<Program> Create(PostgresFixture database) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            // Not "Development": the local .env with the real connection string and token must not be loaded.
            .UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:Postgres", database.ConnectionString)
            // A made-up token in the Bot API format: the options validation needs one.
            .UseSetting("Telegram:BotToken", "123456:TEST-token_for-integration-tests")
            // The tests must not call Telegram: the polling service is removed, the rest of the app is real.
            .ConfigureTestServices(services => services.RemoveAll<IHostedService, TelegramPollingService>()));
}
