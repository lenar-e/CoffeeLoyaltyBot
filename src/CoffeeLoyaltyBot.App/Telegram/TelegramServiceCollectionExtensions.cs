using CoffeeLoyaltyBot.App.Options;
using CoffeeLoyaltyBot.App.Telegram.Handlers;
using Microsoft.Extensions.Options;
using Telegram.Bot;

namespace CoffeeLoyaltyBot.App.Telegram;

public static class TelegramServiceCollectionExtensions
{
    private const string HttpClientName = "Telegram";

    /// <summary>Registers the Bot API client, the update router with its handlers and the long polling service.</summary>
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

        services.AddUpdateHandlers();
        services.AddHostedService<TelegramPollingService>();

        return services;
    }

    /// <summary>
    /// The router and the handlers: scoped, created anew for every update in its own scope,
    /// so they can use the scoped <c>AppDbContext</c>.
    /// </summary>
    public static IServiceCollection AddUpdateHandlers(this IServiceCollection services)
    {
        services.AddScoped<UpdateRouter>();
        services.AddScoped<StartHandler>();
        services.AddScoped<HelpHandler>();
        services.AddScoped<FallbackHandler>();

        return services;
    }
}
