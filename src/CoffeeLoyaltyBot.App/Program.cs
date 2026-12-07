using System.Globalization;
using CoffeeLoyaltyBot.App.Data;
using CoffeeLoyaltyBot.App.Infrastructure;
using CoffeeLoyaltyBot.App.Infrastructure.Configuration;
using CoffeeLoyaltyBot.App.Options;
using CoffeeLoyaltyBot.App.Telegram;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Rewrite;
using Serilog;

// Bootstrap logger: records errors that happen before the configured logger exists
// (missing connection string, unreachable database during migrations).
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Before anything reads the configuration (AddDatabase reads the connection string right away).
    builder.AddDotEnvInDevelopment();

    builder.Services.AddSerilogLogging(builder.Environment);
    builder.Services.AddAppOptions();
    builder.Services.AddCafeTime();
    builder.Services.AddDatabase(builder.Configuration);

    // Hosted services start in registration order, each after the previous one finished starting.
    // First the single-instance lock (ADR-010): a second copy fails here, before it touches anything.
    // The connection string is not null: AddDatabase above has already checked it.
    builder.Services.AddHostedService(serviceProvider => new SingleInstanceLock(
        serviceProvider.GetRequiredService<IConfiguration>().GetConnectionString(DataServiceCollectionExtensions.ConnectionStringName)!,
        serviceProvider.GetRequiredService<ILogger<SingleInstanceLock>>()));

    // Then migrations: the schema is current before the bot and background jobs touch the database.
    builder.Services.AddHostedService<DatabaseMigrator>();
    builder.Services.AddTelegram();

    builder.Services.AddHealthChecks()
        .AddDbContextCheck<AppDbContext>("database", tags: [HealthCheckTags.Ready]);

    var app = builder.Build();

    app.UseSerilogRequestLoggingWithLevels();

    // Legal documents (ARCHITECTURE 14.4): static pages from wwwroot/legal. The bot links to them without ".html"
    // (/legal/privacy), so the address does not depend on how a page is stored; the rewrite maps it to the file.
    app.UseRewriter(new RewriteOptions().AddRewrite(@"^legal/([a-z-]+)$", "legal/$1.html", skipRemainingRules: true));
    app.UseStaticFiles();

    // Liveness: the process is up and serving HTTP. It deliberately runs no checks,
    // so an outage of the database or Quick Resto never makes the container restart.
    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });

    // Readiness: the application can do its work. Runs only the checks tagged "ready".
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains(HealthCheckTags.Ready),
    });

    await app.RunAsync();
    return 0;
}
// HostAbortedException is how design-time tools (dotnet ef) stop the app after building it: not a failure.
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "Application terminated unexpectedly");

    // A non-zero exit code lets the container restart policy react.
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}
