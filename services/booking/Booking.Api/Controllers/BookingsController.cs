using Booking.Api.Models;
using Booking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Booking.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookings;

    public BookingsController(IBookingService bookings)
    {
        _bookings = bookings;
    }

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out var id)
            ? id
            : throw AppException.Unauthorized("Invalid token.");

    /// <summary>Book a seat at an event.</summary>
    [HttpPost]
    public async Task<ActionResult<BookingDto>> Create(CreateBookingRequest request, CancellationToken ct)
    {
        var bearerToken = Request.Headers.Authorization.ToString();
        var created = await _bookings.CreateAsync(request.EventId, CurrentUserId, bearerToken, ct);
        return CreatedAtAction(nameof(GetMine), created);
    }

    /// <summary>Cancel one of my bookings.</summary>
    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<BookingDto>> Cancel(Guid id, CancellationToken ct)
    {
        return Ok(await _bookings.CancelAsync(id, CurrentUserId, ct));
    }

    /// <summary>List my bookings, newest first.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<List<BookingDto>>> GetMine(CancellationToken ct)
    {
        return Ok(await _bookings.GetMineAsync(CurrentUserId, ct));
    }
}
