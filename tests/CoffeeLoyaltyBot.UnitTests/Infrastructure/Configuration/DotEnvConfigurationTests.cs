using CoffeeLoyaltyBot.App.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;

namespace CoffeeLoyaltyBot.UnitTests.Infrastructure.Configuration;

public sealed class DotEnvConfigurationTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("dotenv-tests-");

    [Fact]
    public void Parse_EnvironmentStyleKeys_UsesConfigurationDelimiter()
    {
        var data = DotEnvConfigurationProvider.Parse(["Telegram__BotToken=123:abc", "POSTGRES_DB=coffee"]);

        data["Telegram:BotToken"].ShouldBe("123:abc");
        data["POSTGRES_DB"].ShouldBe("coffee");
    }

    [Fact]
    public void Parse_CommentsBlankAndMalformedLines_AreSkipped()
    {
        var data = DotEnvConfigurationProvider.Parse(["# comment", "", "   ", "no separator", "=no key"]);

        data.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_EmptyValue_IsSkipped()
    {
        var data = DotEnvConfigurationProvider.Parse(["Telegram__BotToken=", "Telegram__ApiBaseUrl=   "]);

        data.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("KEY=value", "value")]
    [InlineData("  KEY  =  value  ", "value")]
    [InlineData("KEY=\"quoted value\"", "quoted value")]
    [InlineData("KEY='single'", "single")]
    [InlineData("KEY=\"unbalanced", "\"unbalanced")]
    [InlineData("KEY=a=b=c", "a=b=c")]
    public void Parse_Value_TrimsAndUnquotes(string line, string expected)
    {
        var data = DotEnvConfigurationProvider.Parse([line]);

        data["KEY"].ShouldBe(expected);
    }

    [Fact]
    public void AddDotEnvFile_EnvironmentVariableSet_EnvironmentVariableWins()
    {
        // A unique prefix isolates this test from the machine's real environment variables.
        var prefix = $"CLB_TEST_{Guid.NewGuid():N}_";
        var path = WriteDotEnv(_root, "Telegram__BotToken=from-dotenv", "Telegram__ApiBaseUrl=https://dotenv.example");
        Environment.SetEnvironmentVariable(prefix + "Telegram__BotToken", "from-environment");
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Telegram:ApiBaseUrl"] = "from-appsettings" })
                .AddEnvironmentVariables(prefix)
                .AddDotEnvFile(path)
                .Build();

            configuration["Telegram:BotToken"].ShouldBe("from-environment");
            configuration["Telegram:ApiBaseUrl"].ShouldBe("https://dotenv.example");
        }
        finally
        {
            Environment.SetEnvironmentVariable(prefix + "Telegram__BotToken", null);
        }
    }

    [Fact]
    public void FindFile_FileInParentDirectory_ReturnsIt()
    {
        var expected = WriteDotEnv(_root, "KEY=value");
        var nested = _root.CreateSubdirectory("src").CreateSubdirectory("App");

        DotEnvConfigurationExtensions.FindFile(nested.FullName).ShouldBe(expected);
    }

    [Fact]
    public void FindFile_NoFileUpToRoot_ReturnsNull()
    {
        var nested = _root.CreateSubdirectory("empty");

        // The temp directory's parents normally have no .env; skip the check if this machine has one there.
        Assert.SkipWhen(
            DotEnvConfigurationExtensions.FindFile(Path.GetTempPath()) is not null,
            "A .env exists above the temp directory.");

        DotEnvConfigurationExtensions.FindFile(nested.FullName).ShouldBeNull();
    }

    public void Dispose() => _root.Delete(recursive: true);

    private static string WriteDotEnv(DirectoryInfo directory, params string[] lines)
    {
        var path = Path.Combine(directory.FullName, DotEnvConfigurationExtensions.FileName);
        File.WriteAllLines(path, lines);
        return path;
    }
}
