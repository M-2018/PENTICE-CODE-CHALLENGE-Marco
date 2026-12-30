using Pentice.Backend.Domain;

namespace Pentice.Backend.Infrastructure;

public class ExponentialRetryPolicy : IRetryPolicy
{
    private readonly TimeSpan _baseDelay = TimeSpan.FromSeconds(1);
    private readonly TimeSpan _maxDelay = TimeSpan.FromSeconds(60);

    public TimeSpan GetDelay(int attempt)
    {
        var exp = Math.Pow(2, Math.Min(attempt, 6));
        var delayMs = _baseDelay.TotalMilliseconds * exp;
        var cappedMs = Math.Min(delayMs, _maxDelay.TotalMilliseconds);
        var jitterFactor = 0.8 + (Random.Shared.NextDouble() * 0.4);
        return TimeSpan.FromMilliseconds(cappedMs * jitterFactor);
    }
}