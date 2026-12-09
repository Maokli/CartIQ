using Microsoft.Extensions.Options;

namespace CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient;

/// <summary>
/// Spaces outgoing requests by <see cref="OpenFoodFactsOptions.MinRequestInterval"/>.
/// Must be a singleton: typed HttpClients are transient, so per-client state would not be shared.
/// </summary>
public sealed class OpenFoodFactsRequestThrottle
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly long _intervalMs;
    private long _nextAllowedAtMs; // Environment.TickCount64 based: monotonic

    public OpenFoodFactsRequestThrottle(IOptions<OpenFoodFactsOptions> options)
        => _intervalMs = (long)options.Value.MinRequestInterval.TotalMilliseconds;

    /// <summary>Completes when the caller may send its next request.</summary>
    public async Task WaitTurnAsync(CancellationToken cancellationToken)
    {
        if (_intervalMs <= 0)
            return;

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var waitMs = _nextAllowedAtMs - Environment.TickCount64;
            if (waitMs > 0)
                await Task.Delay(TimeSpan.FromMilliseconds(waitMs), cancellationToken).ConfigureAwait(false);

            _nextAllowedAtMs = Environment.TickCount64 + _intervalMs;
        }
        finally
        {
            _gate.Release();
        }
    }
}
