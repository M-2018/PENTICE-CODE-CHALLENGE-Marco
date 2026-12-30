using Pentice.Backend.Domain;

namespace Pentice.Backend.Infrastructure;

public class DeliveryBackgroundWorker : BackgroundService
{
    private readonly IBookingStore _store;
    private readonly IDeliveryChannel _channel;
    private readonly IRetryPolicy _retryPolicy;
    private readonly ILogger<DeliveryBackgroundWorker> _logger;

    public DeliveryBackgroundWorker(
        IBookingStore store,
        IDeliveryChannel channel,
        IRetryPolicy retryPolicy,
        ILogger<DeliveryBackgroundWorker> logger)
    {
        _store = store;
        _channel = channel;
        _retryPolicy = retryPolicy;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var pending = (await _store.GetAllAsync(stoppingToken))
                .Where(b => b.Status == DeliveryStatus.Pending)
                .ToList();

            if (pending.Count == 0)
            {
                await Task.Delay(1000, stoppingToken);
                continue;
            }

            foreach (var booking in pending)
            {
                if (stoppingToken.IsCancellationRequested) break;

                booking.Attempts++;
                booking.LastAttemptAt = DateTimeOffset.UtcNow;

                var success = await _channel.DeliverAsync(booking, stoppingToken);
                if (success)
                {
                    booking.Status = DeliveryStatus.Delivered;
                    _logger.LogInformation("Booking {Code} delivered on attempt {Attempt}", booking.Code, booking.Attempts);
                }
                else
                {
                    var delay = _retryPolicy.GetDelay(booking.Attempts);
                    _logger.LogWarning("Booking {Code} delivery attempt {Attempt} failed. Retrying in {Delay}ms", booking.Code, booking.Attempts, delay.TotalMilliseconds);
                    await Task.Delay(delay, stoppingToken);
                }

                await _store.UpdateAsync(booking, stoppingToken);
            }
        }
    }
}