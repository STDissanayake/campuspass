using System.Security.Claims;
using Event.Api.Models;
using Event.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Event.Api.Controllers;

[ApiController]
[Route("api/events")]
[Authorize]
public class EventsController : ControllerBase
{
    private readonly IEventService _events;

    public EventsController(IEventService events)
    {
        _events = events;
    }

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out var id)
            ? id
            : throw AppException.Unauthorized("Invalid token.");

    /// <summary>Create a published event.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Organizer + "," + Roles.Admin)]
    public async Task<ActionResult<EventDto>> Create(CreateEventRequest request, CancellationToken ct)
    {
        var created = await _events.CreateAsync(request, CurrentUserId, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Update an event owned by the organizer or managed by an admin.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Organizer + "," + Roles.Admin)]
    public async Task<ActionResult<EventDto>> Update(Guid id, UpdateEventRequest request, CancellationToken ct)
    {
        return Ok(await _events.UpdateAsync(id, request, CurrentUserId, User.IsInRole(Roles.Admin), ct));
    }

    /// <summary>Cancel an event owned by the organizer or managed by an admin.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = Roles.Organizer + "," + Roles.Admin)]
    public async Task<ActionResult<EventDto>> Cancel(Guid id, CancellationToken ct)
    {
        return Ok(await _events.CancelAsync(id, CurrentUserId, User.IsInRole(Roles.Admin), ct));
    }

    /// <summary>Search published upcoming events.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedEventsDto>> Search(
        [FromQuery] string? q,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        return Ok(await _events.SearchAsync(q, fromDate, toDate, page, pageSize, ct));
    }

    /// <summary>Get an event by ID, including remaining seats.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventDto>> Get(Guid id, CancellationToken ct)
    {
        return Ok(await _events.GetAsync(id, ct));
    }
}
