using CoffeeLoyaltyBot.App.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace CoffeeLoyaltyBot.IntegrationTests.Infrastructure;

public sealed class SingleInstanceLockTests(PostgresFixture database)
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartAsync_AnotherCopyHoldsLock_ThrowsAndDoesNotTakeIt()
    {
        await using var first = CreateLock();
        await using var second = CreateLock();
        await first.StartAsync(_ct);

        var exception = await Should.ThrowAsync<InvalidOperationException>(() => second.StartAsync(_ct));

        exception.Message.ShouldContain("Another copy of the application is already running");
    }

    [Fact]
    public async Task StopAsync_FirstCopyStopped_SecondCopyTakesLock()
    {
        await using var first = CreateLock();
        await using var second = CreateLock();
        await first.StartAsync(_ct);
        await Should.ThrowAsync<InvalidOperationException>(() => second.StartAsync(_ct));

        await first.StopAsync(_ct);

        await Should.NotThrowAsync(() => second.StartAsync(_ct));
    }

    [Fact]
    public async Task Application_HostedServices_LockStartsFirstThenMigrations()
    {
        await using var app = TestApplication.Create(database);

        // Hosted services start in this order, each after the previous one finished starting:
        // a second copy fails on the lock before it migrates the database or starts the bot.
        var hostedServices = app.Services.GetServices<IHostedService>().ToList();

        hostedServices[0].ShouldBeOfType<SingleInstanceLock>();
        hostedServices[1].ShouldBeOfType<DatabaseMigrator>();
    }

    private SingleInstanceLock CreateLock() =>
        new(database.ConnectionString, NullLogger<SingleInstanceLock>.Instance);
}
