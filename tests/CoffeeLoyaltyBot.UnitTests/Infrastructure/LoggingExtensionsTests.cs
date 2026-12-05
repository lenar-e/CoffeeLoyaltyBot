using CoffeeLoyaltyBot.App.Infrastructure;
using CoffeeLoyaltyBot.Domain.Common;
using Microsoft.AspNetCore.Http;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace CoffeeLoyaltyBot.UnitTests.Infrastructure;

public sealed class LoggingExtensionsTests
{
    [Theory]
    [InlineData("/health/live", 200, LogEventLevel.Debug)]
    [InlineData("/health/ready", 200, LogEventLevel.Debug)]
    [InlineData("/health/ready", 503, LogEventLevel.Warning)]
    [InlineData("/legal/privacy", 200, LogEventLevel.Information)]
    [InlineData("/legal/privacy", 404, LogEventLevel.Information)]
    [InlineData("/legal/privacy", 500, LogEventLevel.Error)]
    public void GetRequestLogLevel_PathAndStatus_ReturnsExpectedLevel(string path, int statusCode, LogEventLevel expected)
    {
        var context = CreateContext(path, statusCode);

        var level = LoggingExtensions.GetRequestLogLevel(context, elapsedMilliseconds: 1, exception: null);

        level.ShouldBe(expected);
    }

    [Fact]
    public void GetRequestLogLevel_Exception_ReturnsError()
    {
        var context = CreateContext("/legal/privacy", 200);

        var level = LoggingExtensions.GetRequestLogLevel(context, 1, new InvalidOperationException());

        level.ShouldBe(LogEventLevel.Error);
    }

    [Fact]
    public void MaskPersonalData_DestructuredPhone_LogsMaskedNumber()
    {
        var sink = new CollectingSink();
        using var logger = new LoggerConfiguration().MaskPersonalData().WriteTo.Sink(sink).CreateLogger();

        logger.Information("Contact {@Phone}", PhoneNumber.Parse("+79991234567"));

        var logEvent = sink.Events.ShouldHaveSingleItem();
        logEvent.Properties["Phone"].ToString().ShouldBe("\"+7******4567\"");
    }

    private static DefaultHttpContext CreateContext(string path, int statusCode)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Response.StatusCode = statusCode;
        return context;
    }

    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
