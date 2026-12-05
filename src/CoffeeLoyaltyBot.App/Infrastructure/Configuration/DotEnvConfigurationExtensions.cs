using Microsoft.Extensions.Configuration.EnvironmentVariables;

namespace CoffeeLoyaltyBot.App.Infrastructure.Configuration;

public static class DotEnvConfigurationExtensions
{
    public const string FileName = ".env";

    /// <summary>
    /// In Development, adds the nearest <c>.env</c> (the repository root) to the configuration. Production reads
    /// only real environment variables (Dokploy), even if a <c>.env</c> file happens to be next to the app.
    /// </summary>
    public static WebApplicationBuilder AddDotEnvInDevelopment(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (builder.Environment.IsDevelopment() && FindFile(builder.Environment.ContentRootPath) is { } path)
        {
            builder.Configuration.AddDotEnvFile(path);
        }

        return builder;
    }

    /// <summary>
    /// Adds a <c>.env</c> file right before the environment variables source: a real environment variable
    /// still wins, while <c>.env</c> wins over appsettings and user-secrets.
    /// </summary>
    public static IConfigurationBuilder AddDotEnvFile(this IConfigurationBuilder builder, string path)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var source = new DotEnvConfigurationSource(path);
        var environmentVariables = builder.Sources
            .Select((s, index) => (s, index))
            .FirstOrDefault(pair => pair.s is EnvironmentVariablesConfigurationSource);

        if (environmentVariables.s is null)
        {
            builder.Sources.Add(source);
        }
        else
        {
            builder.Sources.Insert(environmentVariables.index, source);
        }

        return builder;
    }

    /// <summary>The first <c>.env</c> in <paramref name="startDirectory"/> or its parents; null if none.</summary>
    public static string? FindFile(string startDirectory)
    {
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, FileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
