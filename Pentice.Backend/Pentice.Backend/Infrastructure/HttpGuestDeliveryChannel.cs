using System.Net.Http.Json;
using Pentice.Backend.Domain;

namespace Pentice.Backend.Infrastructure;

public class HttpGuestDeliveryChannel : IDeliveryChannel
{
    private readonly HttpClient _http;

    public HttpGuestDeliveryChannel(HttpClient http)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromSeconds(5);
    }

    public async Task<bool> DeliverAsync(Booking booking, CancellationToken ct = default)
    {
        var payload = new DeliveryPayload(booking.DeliveryId, booking.Code, booking.ReservationId);
        try
        {
            var res = await _http.PostAsJsonAsync("/guest/inbox", payload, ct);
            return res.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}