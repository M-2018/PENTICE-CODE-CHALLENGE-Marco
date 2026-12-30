using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;

namespace Pentice.Backend.Controllers;

public class MetricsState
{
    public int DeliveriesTotal { get; set; }
    public int DeliveriesFailedTotal { get; set; }
    public int RetriesTotal { get; set; }
    public ConcurrentBag<double> LatenciesMs { get; } = new();
}

[ApiController]
[Route("metrics")]
public class MetricsController : ControllerBase
{
    private readonly MetricsState _m;
    public MetricsController(MetricsState m) => _m = m;

    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        deliveriesTotal = _m.DeliveriesTotal,
        deliveriesFailedTotal = _m.DeliveriesFailedTotal,
        retriesTotal = _m.RetriesTotal,
        avgLatencyMs = _m.LatenciesMs.Any() ? Math.Round(_m.LatenciesMs.Average(), 2) : 0
    });
}