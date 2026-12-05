using CoffeeLoyaltyBot.App.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace CoffeeLoyaltyBot.IntegrationTests.Infrastructure;

/// <summary>
/// One PostgreSQL container for the whole test assembly (registered in <c>AssemblyInfo.cs</c>).
/// All migrations are applied once at start, so a broken migration fails every test.
/// Tests call <see cref="ResetAsync"/> first to start from empty tables.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    // The same image as docker-compose.yml and production.
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    private DbContextOptions<AppDbContext>? _options;

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();

        // The same configuration as AddDatabase in the application.
        var builder = new DbContextOptionsBuilder<AppDbContext>();
        DataServiceCollectionExtensions.ConfigureDbContext(builder, ConnectionString);
        _options = builder.Options;

        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>A new context, configured exactly like the application's one.</summary>
    public AppDbContext CreateDbContext() =>
        new(_options ?? throw new InvalidOperationException("The fixture is not initialized."));

    /// <summary>Deletes all rows from the application's tables; the migration history stays.</summary>
    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = CreateDbContext();

        var tables = dbContext.Model.GetEntityTypes()
            .Select(entityType => entityType.GetTableName())
            .OfType<string>()
            .Distinct()
            .Select(table => $"\"{table}\"");

        // Table names come from the EF model, not from user input.
        var sql = $"TRUNCATE TABLE {string.Join(", ", tables)} CASCADE";
        await dbContext.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }
}
