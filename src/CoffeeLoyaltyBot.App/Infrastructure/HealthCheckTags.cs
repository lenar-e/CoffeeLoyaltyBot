namespace CoffeeLoyaltyBot.App.Infrastructure;

/// <summary>Tags that select which health checks an endpoint runs.</summary>
public static class HealthCheckTags
{
    /// <summary>Checks for <c>/health/ready</c>: the application can do its work.</summary>
    public const string Ready = "ready";
}
