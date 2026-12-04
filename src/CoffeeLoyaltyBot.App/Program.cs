using CoffeeLoyaltyBot.App.Data;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddHealthChecks();

var app = builder.Build();

// Liveness: the process is up and serving HTTP. It deliberately runs no checks,
// so an outage of the database or Quick Resto never makes the container restart.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });

app.Run();
