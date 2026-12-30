using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Pentice.Backend.Domain;

namespace Pentice.Backend.Controllers;

[ApiController]
[Authorize]
[Route("")]
public class BookingsController : ControllerBase
{
    private readonly IBookingStore _store;
    private readonly ICodeGenerator _codeGenerator;

    public BookingsController(IBookingStore store, ICodeGenerator codeGenerator)
    {
        _store = store;
        _codeGenerator = codeGenerator;
    }

    [HttpPost("bookings")]
    [EnableRateLimiting("bookings")]
    public async Task<IActionResult> CreateBooking([FromBody] BookingRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.ReservationId) || string.IsNullOrWhiteSpace(req.Guest))
            return BadRequest(new { error = "reservationId and guest are required" });

        var code = await _store.GenerateUniqueCodeAsync(_codeGenerator.Generate);

        var booking = new Booking
        {
            ReservationId = req.ReservationId,
            Guest = req.Guest,
            Code = code,
            Status = DeliveryStatus.Pending
        };

        await _store.SaveAsync(booking);

        return Created($"/{code}", new { reservationId = booking.ReservationId, status = "pending_delivery" });
    }

    [HttpGet("{code}")]
    public async Task<IActionResult> GetByCode(string code)
    {
        var booking = await _store.GetByCodeAsync(code);
        if (booking is null)
            return NotFound(new { error = "code_not_found" });

        return Ok(new
        {
            reservationId = booking.ReservationId,
            guest = booking.Guest,
            code = booking.Code
        });
    }

    [HttpGet("bookings/{reservationId}/status")]
    public async Task<IActionResult> GetStatus(string reservationId)
    {
        var booking = await _store.GetByReservationIdAsync(reservationId);
        if (booking is null)
            return NotFound(new { error = "reservation_not_found" });

        return Ok(new
        {
            reservationId = booking.ReservationId,
            status = booking.Status.ToString().ToLowerInvariant(),
            attempts = booking.Attempts,
            lastAttemptAt = booking.LastAttemptAt
        });
    }
}