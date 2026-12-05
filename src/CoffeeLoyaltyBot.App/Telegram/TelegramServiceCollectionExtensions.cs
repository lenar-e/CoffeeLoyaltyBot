using CoffeeLoyaltyBot.App.Options;
using Microsoft.Extensions.Options;
using Telegram.Bot;

namespace CoffeeLoyaltyBot.App.Telegram;

public static class TelegramServiceCollectionExtensions
{
    private const string HttpClientName = "Telegram";

    /// <summary>Registers the Bot API client and the long polling service.</summary>
    public static IServiceCollection AddTelegram(this IServiceCollection services)
    {
        services.AddHttpClient(HttpClientName)
            // The bot token is part of every request URL: HTTP request logging must stay off (ARCHITECTURE 11.2).
            .RemoveAllLoggers()
            // The client lives as long as the app; recycling pooled connections keeps it following DNS changes.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            })
            .SetHandlerLifetime(Timeout.InfiniteTimeSpan);

        services.AddSingleton<ITelegramBotClient>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<TelegramOptions>>().Value;
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName);
            return new TelegramBotClient(new TelegramBotClientOptions(options.BotToken, options.ApiBaseUrl), httpClient);
        });

        services.AddHostedService<TelegramPollingService>();

        return services;
    }
}
