using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;
using Pentice.Backend.Domain;

namespace Pentice.Backend.Controllers;

[ApiController]
[Route("guest")]
public class GuestStubController : ControllerBase
{
    private readonly GuestStubState _state;

    public GuestStubController(GuestStubState state)
    {
        _state = state;
    }

    [HttpPost("mode")]
    public IActionResult SetMode([FromBody] GuestModeRequest req)
    {
        _state.IsOffline = req.Mode.Equals("offline", StringComparison.OrdinalIgnoreCase);
        return Ok(new { mode = _state.IsOffline ? "offline" : "online" });
    }

    [HttpPost("inbox")]
    public async Task<IActionResult> Receive([FromBody] DeliveryPayload payload)
    {
        if (_state.IsOffline)
        {
            await Task.Delay(100);
            return StatusCode(503);
        }

        if (_state.Inbox.Any(d => d.DeliveryId == payload.DeliveryId))
        {
            _state.DuplicateCount++;
            return Ok(new { ack = true, duplicate = true });
        }

        _state.Inbox.Add(new ReceivedDelivery(
            payload.DeliveryId, payload.ConfirmationCode, payload.ReservationId, DateTimeOffset.UtcNow));

        return Ok(new { ack = true, duplicate = false });
    }

    [HttpGet("inbox")]
    public IActionResult GetInbox()
    {
        return Ok(new
        {
            received = _state.Inbox,
            duplicates = _state.DuplicateCount
        });
    }
}

public class GuestStubState
{
    public bool IsOffline { get; set; }
    public ConcurrentBag<ReceivedDelivery> Inbox { get; } = new();
    public int DuplicateCount { get; set; }
}

public record ReceivedDelivery(string DeliveryId, string ConfirmationCode, string ReservationId, DateTimeOffset ReceivedAt);