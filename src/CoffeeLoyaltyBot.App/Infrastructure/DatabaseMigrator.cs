using CoffeeLoyaltyBot.App.Data;
using Microsoft.EntityFrameworkCore;

namespace CoffeeLoyaltyBot.App.Infrastructure;

/// <summary>
/// Applies pending EF Core migrations when the application starts (ADR-018).
/// </summary>
/// <remarks>
/// Hosted services start in registration order, and the host waits for <see cref="StartAsync"/>
/// to finish, so this service must be registered before the bot and background jobs:
/// they then always run against the current schema. A failed migration (or an unreachable
/// database) throws, the host fails to start and the container is restarted; a broken release
/// is rolled back by deploying the previous image.
/// </remarks>
public sealed class DatabaseMigrator(IServiceScopeFactory scopeFactory, ILogger<DatabaseMigrator> logger)
    : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // AppDbContext is scoped: a hosted service is a singleton, so it needs its own scope.
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pending = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count == 0)
        {
            logger.LogInformation("Database schema is up to date");
            return;
        }

        logger.LogInformation(
            "Applying {MigrationCount} database migrations: {Migrations}",
            pending.Count,
            pending);

        await dbContext.Database.MigrateAsync(cancellationToken);

        logger.LogInformation("Database migrations applied");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
