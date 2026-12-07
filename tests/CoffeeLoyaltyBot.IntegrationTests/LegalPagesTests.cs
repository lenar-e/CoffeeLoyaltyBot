using System.Net;
using System.Text.RegularExpressions;
using CoffeeLoyaltyBot.IntegrationTests.Infrastructure;

namespace CoffeeLoyaltyBot.IntegrationTests;

/// <summary>Legal documents (ARCHITECTURE 14.4) served by the whole application at the addresses the bot links to.</summary>
public sealed partial class LegalPagesTests(PostgresFixture database)
{
    [Theory]
    [InlineData("privacy")]
    [InlineData("consent-pd")]
    [InlineData("consent-marketing")]
    [InlineData("rules")]
    public async Task Get_DocumentWithoutExtension_ReturnsHtmlPage(string document)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = TestApplication.Create(database);
        using var client = app.CreateClient();

        var response = await client.GetAsync(new Uri($"/legal/{document}", UriKind.Relative), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/html");
    }

    [Theory]
    [InlineData("privacy")]
    [InlineData("consent-pd")]
    [InlineData("consent-marketing")]
    [InlineData("rules")]
    public async Task Get_Document_ShowsTheEditionItDeclares(string document)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = TestApplication.Create(database);
        using var client = app.CreateClient();

        var html = await client.GetStringAsync(new Uri($"/legal/{document}", UriKind.Relative), ct);

        // The machine-readable edition is what a consent stores; the guest must see the same date.
        var edition = DocumentVersionMeta().Match(html);
        edition.Success.ShouldBeTrue("the page has no <meta name=\"document-version\">");
        html.ShouldContain($"Редакция от <time datetime=\"{edition.Groups["version"].Value}\">");
    }

    [Theory]
    [InlineData("/legal/terms")]
    [InlineData("/legal/Privacy")]
    [InlineData("/legal/")]
    public async Task Get_UnknownDocument_ReturnsNotFound(string path)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = TestApplication.Create(database);
        using var client = app.CreateClient();

        var response = await client.GetAsync(new Uri(path, UriKind.Relative), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Get_Stylesheet_ReturnsCss()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = TestApplication.Create(database);
        using var client = app.CreateClient();

        var response = await client.GetAsync(new Uri("/legal/legal.css", UriKind.Relative), ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/css");
    }

    [GeneratedRegex("""<meta name="document-version" content="(?<version>\d{4}-\d{2}-\d{2})">""")]
    private static partial Regex DocumentVersionMeta();
}
