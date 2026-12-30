using Microsoft.AspNetCore.Mvc;
using Pentice.Backend.Domain;

namespace Pentice.Backend.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    private readonly IBookingStore _store;

    public HealthController(IBookingStore store) => _store = store;

    [HttpGet]
    public async Task<IActionResult> Health()
    {
        var all = await _store.GetAllAsync();
        var pending = all.Count(b => b.Status == DeliveryStatus.Pending);

        return Ok(new
        {
            status = "ok",
            pendingDeliveries = pending,
            totalBookings = all.Count
        });
    }
}