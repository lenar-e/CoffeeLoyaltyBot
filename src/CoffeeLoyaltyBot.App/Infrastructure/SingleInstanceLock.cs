using Npgsql;

namespace CoffeeLoyaltyBot.App.Infrastructure;

/// <summary>
/// Makes sure only one copy of the application works with the database (ADR-010): long polling and
/// background jobs are not built for concurrent copies. Takes a PostgreSQL advisory lock at startup;
/// if another copy holds it, startup fails, so migrations, the bot and the jobs never start.
/// </summary>
/// <remarks>
/// <para>
/// A session advisory lock lives as long as the connection that took it, so the service keeps its own
/// connection open while the application runs. Closing the connection (or the process dying) releases the lock.
/// </para>
/// <para>
/// The connection is not pooled: a pooled connection "closed" by the code goes back to the pool and stays open,
/// and the lock with it. For the same reason it is not taken from EF Core.
/// </para>
/// <para>
/// Hosted services start in registration order and the host waits for each one, so this service must be
/// registered first. They stop in reverse order: the lock is released last, after the bot and the jobs stopped.
/// </para>
/// </remarks>
public sealed class SingleInstanceLock(string connectionString, ILogger<SingleInstanceLock> logger)
    : IHostedService, IAsyncDisposable
{
    /// <summary>The lock id, the same in every copy of the application: "Coffee" in ASCII.</summary>
    public const long LockKey = 0x436F_6666_6565;

    private NpgsqlConnection? _connection;

    /// <exception cref="InvalidOperationException">Another copy of the application holds the lock.</exception>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Pooling = false,
            // Visible in pg_stat_activity: shows which connection holds the lock.
            ApplicationName = "CoffeeLoyaltyBot single-instance lock",
        };

        var connection = new NpgsqlConnection(builder.ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);

            await using var command = new NpgsqlCommand("SELECT pg_try_advisory_lock(@key)", connection);
            command.Parameters.AddWithValue("key", LockKey);
            var acquired = await command.ExecuteScalarAsync(cancellationToken) is true;

            if (!acquired)
            {
                throw new InvalidOperationException(
                    "Another copy of the application is already running: the single-instance lock is taken (ADR-010). "
                    + "Stop the other copy before starting this one.");
            }
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }

        _connection = connection;
        logger.LogInformation("Single-instance lock acquired");
    }

    /// <summary>Closes the connection: PostgreSQL releases the lock.</summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_connection is null)
        {
            return;
        }

        await DisposeAsync();
        logger.LogInformation("Single-instance lock released");
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }
}
