namespace CoffeeLoyaltyBot.App.Infrastructure;

public static class TimeServiceCollectionExtensions
{
    /// <summary>
    /// Registers the system <see cref="TimeProvider"/> (tests replace it with <c>FakeTimeProvider</c>)
    /// and <see cref="CafeClock"/>. Code never reads <c>DateTime.Now</c> directly (ADR-019).
    /// </summary>
    public static IServiceCollection AddCafeTime(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddSingleton<CafeClock>();
}
