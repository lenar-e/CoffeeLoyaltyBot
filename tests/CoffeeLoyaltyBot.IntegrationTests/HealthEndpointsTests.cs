using System.Net;
using CoffeeLoyaltyBot.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CoffeeLoyaltyBot.IntegrationTests;

/// <summary>Starts the whole application in memory against the test container.</summary>
public sealed class HealthEndpointsTests(PostgresFixture database)
{
    [Fact]
    public async Task Ready_DatabaseAvailable_ReturnsHealthy()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            // Not "Development": user secrets with the local connection string must not be loaded.
            .UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:Postgres", database.ConnectionString));
        using var client = app.CreateClient();

        var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(ct)).ShouldBe("Healthy");
    }
}
