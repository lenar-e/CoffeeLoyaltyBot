using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;

namespace CoffeeLoyaltyBot.UnitTests.Telegram;

/// <summary>
/// A Bot API client for tests: <c>getUpdates</c> returns the queued batches or throws the queued exceptions,
/// then waits like a real long poll until cancelled. Every call is recorded with the fake time it was made at.
/// </summary>
internal sealed class FakeTelegramBotClient(TimeProvider timeProvider) : ITelegramBotClient, IDisposable
{
    private readonly Queue<Func<Update[]>> _responses = new();
    private readonly List<GetUpdatesCall> _calls = [];
    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _callMade = new(0);

    // The polling service does not subscribe to the client's events.
    public event AsyncEventHandler<ApiRequestEventArgs>? OnMakingApiRequest { add { } remove { } }

    public event AsyncEventHandler<ApiResponseEventArgs>? OnApiResponseReceived { add { } remove { } }

    public long BotId => 1;

    public bool LocalBotServer => false;

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(100);

    public IExceptionParser ExceptionsParser { get; set; } = new DefaultExceptionParser();

    public IReadOnlyList<GetUpdatesCall> Calls
    {
        get
        {
            lock (_lock)
            {
                return [.. _calls];
            }
        }
    }

    public void ReturnUpdates(params Update[] updates) => _responses.Enqueue(() => updates);

    public void Throw(Exception exception) => _responses.Enqueue(() => throw exception);

    public async Task<TResponse> SendRequest<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        var getUpdates = request as GetUpdatesRequest
            ?? throw new NotSupportedException($"Unexpected request {request.MethodName}.");

        Func<Update[]>? response;
        lock (_lock)
        {
            _calls.Add(new GetUpdatesCall(getUpdates.Offset, [.. getUpdates.AllowedUpdates ?? []], timeProvider.GetUtcNow()));
            _responses.TryDequeue(out response);
        }

        _callMade.Release();

        if (response is null)
        {
            // Nothing queued: behave like a long poll with no updates until the service stops.
            await Task.Delay(System.Threading.Timeout.Infinite, cancellationToken);
        }

        return (TResponse)(object)response!();
    }

    /// <summary>
    /// Waits until <paramref name="count"/> calls have been made. Calls a step (for example, advancing the fake time)
    /// between short waits, so a retry delay scheduled on the fake clock eventually elapses.
    /// </summary>
    public async Task WaitForCallsAsync(int count, Action? betweenWaits = null)
    {
        for (var attempt = 0; attempt < 200 && Calls.Count < count; attempt++)
        {
            await _callMade.WaitAsync(TimeSpan.FromMilliseconds(50));
            betweenWaits?.Invoke();
        }

        Calls.Count.ShouldBeGreaterThanOrEqualTo(count);
    }

    public void Dispose() => _callMade.Dispose();

    public Task<bool> TestApi(CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task DownloadFile(string filePath, Stream destination, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task DownloadFile(TGFile file, Stream destination, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    internal sealed record GetUpdatesCall(
        int? Offset,
        IReadOnlyList<global::Telegram.Bot.Types.Enums.UpdateType> AllowedUpdates,
        DateTimeOffset At);
}
