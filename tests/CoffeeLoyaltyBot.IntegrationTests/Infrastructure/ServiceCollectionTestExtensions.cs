using Microsoft.Extensions.DependencyInjection;

namespace CoffeeLoyaltyBot.IntegrationTests.Infrastructure;

internal static class ServiceCollectionTestExtensions
{
    /// <summary>Removes the registrations of <typeparamref name="TService"/> implemented by <typeparamref name="TImplementation"/>.</summary>
    public static IServiceCollection RemoveAll<TService, TImplementation>(this IServiceCollection services)
        where TImplementation : TService
    {
        var registrations = services
            .Where(d => d.ServiceType == typeof(TService) && d.ImplementationType == typeof(TImplementation))
            .ToList();

        foreach (var registration in registrations)
        {
            services.Remove(registration);
        }

        return services;
    }
}
