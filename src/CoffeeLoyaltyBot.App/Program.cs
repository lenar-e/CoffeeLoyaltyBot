using CoffeeLoyaltyBot.App.Data;
using CoffeeLoyaltyBot.App.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDatabase(builder.Configuration);

// Registered first: hosted services start in order, so the schema is current
// before anything else (the bot, background jobs) touches the database.
builder.Services.AddHostedService<DatabaseMigrator>();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database", tags: [HealthCheckTags.Ready]);

var app = builder.Build();

// Liveness: the process is up and serving HTTP. It deliberately runs no checks,
// so an outage of the database or Quick Resto never makes the container restart.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });

// Readiness: the application can do its work. Runs only the checks tagged "ready".
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains(HealthCheckTags.Ready),
});

app.Run();
