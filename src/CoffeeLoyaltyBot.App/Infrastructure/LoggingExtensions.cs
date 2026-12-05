using System.Globalization;
using CoffeeLoyaltyBot.Domain.Common;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace CoffeeLoyaltyBot.App.Infrastructure;

/// <summary>Serilog setup: structured logs to stdout, no personal data (ARCHITECTURE.md, section 11).</summary>
public static class LoggingExtensions
{
    /// <summary>
    /// Replaces the default logging with Serilog. Levels come from the <c>Serilog</c> configuration section;
    /// the output is JSON in Production (for the Dokploy log panel) and readable text elsewhere.
    /// </summary>
    public static IServiceCollection AddSerilogLogging(this IServiceCollection services, IHostEnvironment environment) =>
        services.AddSerilog((serviceProvider, logger) =>
        {
            logger
                .ReadFrom.Configuration(serviceProvider.GetRequiredService<IConfiguration>())
                .Enrich.FromLogContext()
                .MaskPersonalData();

            if (environment.IsProduction())
            {
                logger.WriteTo.Console(new RenderedCompactJsonFormatter());
            }
            else
            {
                logger.WriteTo.Console(formatProvider: CultureInfo.InvariantCulture);
            }
        });

    /// <summary>
    /// Destructuring rules that keep personal data out of logs even when an object is logged with <c>{@Value}</c>.
    /// Without them Serilog would write the <see cref="PhoneNumber.Value"/> property, the full number.
    /// </summary>
    public static LoggerConfiguration MaskPersonalData(this LoggerConfiguration logger) =>
        logger.Destructure.ByTransforming<PhoneNumber>(phone => phone.Masked());

    /// <summary>One log line per HTTP request instead of several lines from ASP.NET Core.</summary>
    public static IApplicationBuilder UseSerilogRequestLoggingWithLevels(this IApplicationBuilder app) =>
        app.UseSerilogRequestLogging(options => options.GetLevel = GetRequestLogLevel);

    /// <summary>
    /// Health probes run every few seconds: successful ones are hidden below Information,
    /// a failing readiness probe is a warning, any other failure is an error.
    /// </summary>
    public static LogEventLevel GetRequestLogLevel(HttpContext context, double elapsedMilliseconds, Exception? exception)
    {
        ArgumentNullException.ThrowIfNull(context);

        var isHealthProbe = context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase);
        var isServerError = exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError;

        return (isHealthProbe, isServerError) switch
        {
            (true, false) => LogEventLevel.Debug,
            (true, true) => LogEventLevel.Warning,
            (false, true) => LogEventLevel.Error,
            (false, false) => LogEventLevel.Information,
        };
    }
}
