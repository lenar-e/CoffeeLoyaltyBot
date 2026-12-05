namespace CoffeeLoyaltyBot.App.Infrastructure.Configuration;

/// <summary>
/// Reads a <c>.env</c> file: <c>KEY=VALUE</c> lines with the same names as environment variables,
/// <c>__</c> becomes the configuration key delimiter (<c>Telegram__BotToken</c> → <c>Telegram:BotToken</c>).
/// </summary>
/// <remarks>
/// Only what this project's <c>.env</c> needs: comments (<c>#</c>), blank lines, optional quotes around a value.
/// An empty value is skipped, so <c>Telegram__BotToken=</c> copied from <c>.env.example</c> does not hide
/// a value from user-secrets.
/// </remarks>
public sealed class DotEnvConfigurationProvider(string path) : ConfigurationProvider
{
    public override void Load() => Data = Parse(File.ReadAllLines(path));

    public static Dictionary<string, string?> Parse(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            var separator = line.IndexOf('=', StringComparison.Ordinal);
            if (line.Length == 0 || line.StartsWith('#') || separator <= 0)
            {
                continue;
            }

            var key = line[..separator].Trim().Replace("__", ConfigurationPath.KeyDelimiter, StringComparison.Ordinal);
            var value = Unquote(line[(separator + 1)..].Trim());
            if (value.Length > 0)
            {
                data[key] = value;
            }
        }

        return data;
    }

    private static string Unquote(string value) =>
        value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0]
            ? value[1..^1]
            : value;
}
