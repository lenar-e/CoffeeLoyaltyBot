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

        return services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());
    }
}
