using Microsoft.EntityFrameworkCore;

namespace CoffeeLoyaltyBot.App.Data;

public static class DataServiceCollectionExtensions
{
    public const string ConnectionStringName = "Postgres";

    /// <summary>Registers <see cref="AppDbContext"/> on PostgreSQL with snake_case names.</summary>
    /// <exception cref="InvalidOperationException">The connection string is not configured.</exception>
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is not configured. "
                + "Locally: dotnet user-secrets set \"ConnectionStrings:Postgres\" \"<connection string>\" "
                + "--project src/CoffeeLoyaltyBot.App. On the server: ConnectionStrings__Postgres.");
        }

        return services.AddDbContext<AppDbContext>(options => ConfigureDbContext(options, connectionString));
    }

    /// <summary>
    /// PostgreSQL with snake_case names. Shared by <see cref="AddDatabase"/> and the integration tests,
    /// so the tests use exactly the production configuration.
    /// </summary>
    public static DbContextOptionsBuilder ConfigureDbContext(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention();
}
