using Event.Api.Data;
using Event.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Event.Api.Services;

public interface IEventService
{
    Task<EventDto> CreateAsync(CreateEventRequest request, Guid organizerId, CancellationToken ct = default);
    Task<EventDto> UpdateAsync(Guid id, UpdateEventRequest request, Guid organizerId, bool isAdmin, CancellationToken ct = default);
    Task<EventDto> CancelAsync(Guid id, Guid organizerId, bool isAdmin, CancellationToken ct = default);
    Task<PagedEventsDto> SearchAsync(string? q, DateTime? fromDate, DateTime? toDate, int page, int pageSize, CancellationToken ct = default);
    Task<EventDto> GetAsync(Guid id, CancellationToken ct = default);
}

public class EventService : IEventService
{
    private readonly EventDbContext _db;

    public EventService(EventDbContext db)
    {
        _db = db;
    }

    public async Task<EventDto> CreateAsync(CreateEventRequest request, Guid organizerId, CancellationToken ct = default)
    {
        var startsAt = ToUtc(request.StartsAt);
        if (startsAt <= DateTime.UtcNow)
            throw AppException.BadRequest("Event start time must be in the future.");

        var campusEvent = new CampusEvent
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Venue = request.Venue.Trim(),
            StartsAt = startsAt,
            Capacity = request.Capacity,
            BookedSeats = 0,
            Status = EventStatus.Published,
            OrganizerId = organizerId,
            CreatedAt = DateTime.UtcNow,
        };

        _db.Events.Add(campusEvent);
        await _db.SaveChangesAsync(ct);

        // Week 3: publish event.created to Kafka.
        return EventDto.From(campusEvent);
    }

    public async Task<EventDto> UpdateAsync(Guid id, UpdateEventRequest request, Guid organizerId, bool isAdmin, CancellationToken ct = default)
    {
        var campusEvent = await _db.Events.FirstOrDefaultAsync(e => e.Id == id, ct)
                          ?? throw AppException.NotFound("Event not found.");

        EnsureCanManage(campusEvent, organizerId, isAdmin);
        if (campusEvent.Status == EventStatus.Cancelled)
            throw AppException.Conflict("Cancelled events cannot be updated.");

        var startsAt = ToUtc(request.StartsAt);
        if (startsAt <= DateTime.UtcNow)
            throw AppException.BadRequest("Event start time must be in the future.");
        if (request.Capacity < campusEvent.BookedSeats)
            throw AppException.BadRequest("Capacity cannot be less than the number of booked seats.");

        campusEvent.Title = request.Title.Trim();
        campusEvent.Description = request.Description.Trim();
        campusEvent.Venue = request.Venue.Trim();
        campusEvent.StartsAt = startsAt;
        campusEvent.Capacity = request.Capacity;
        await _db.SaveChangesAsync(ct);
        return EventDto.From(campusEvent);
    }

    public async Task<EventDto> CancelAsync(Guid id, Guid organizerId, bool isAdmin, CancellationToken ct = default)
    {
        var campusEvent = await _db.Events.FirstOrDefaultAsync(e => e.Id == id, ct)
                          ?? throw AppException.NotFound("Event not found.");

        EnsureCanManage(campusEvent, organizerId, isAdmin);
        if (campusEvent.Status == EventStatus.Cancelled)
            throw AppException.Conflict("Event is already cancelled.");

        campusEvent.Status = EventStatus.Cancelled;
        await _db.SaveChangesAsync(ct);

        // Week 3: publish event.cancelled to Kafka.
        return EventDto.From(campusEvent);
    }

    public async Task<PagedEventsDto> SearchAsync(
        string? q, DateTime? fromDate, DateTime? toDate, int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1)
            throw AppException.BadRequest("Page must be greater than zero.");
        if (pageSize < 1 || pageSize > 50)
            throw AppException.BadRequest("Page size must be between 1 and 50.");

        var utcFromDate = fromDate.HasValue ? ToUtc(fromDate.Value) : (DateTime?)null;
        var utcToDate = toDate.HasValue ? ToUtc(toDate.Value) : (DateTime?)null;
        if (utcFromDate.HasValue && utcToDate.HasValue && utcFromDate.Value > utcToDate.Value)
            throw AppException.BadRequest("fromDate cannot be later than toDate.");

        var now = DateTime.UtcNow;
        var query = _db.Events.AsNoTracking()
            .Where(e => e.Status == EventStatus.Published && e.StartsAt > now);

        if (utcFromDate.HasValue)
            query = query.Where(e => e.StartsAt >= utcFromDate.Value);
        if (utcToDate.HasValue)
            query = query.Where(e => e.StartsAt <= utcToDate.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var keyword = q.Trim().ToLower();
            query = query.Where(e => e.Title.ToLower().Contains(keyword) || e.Venue.ToLower().Contains(keyword));
        }

        var totalCount = await query.CountAsync(ct);
        var events = await query.OrderBy(e => e.StartsAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return new PagedEventsDto(events.Select(EventDto.From).ToList(), page, pageSize, totalCount);
    }

    public async Task<EventDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var campusEvent = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct)
                          ?? throw AppException.NotFound("Event not found.");
        return EventDto.From(campusEvent);
    }

    private static void EnsureCanManage(CampusEvent campusEvent, Guid organizerId, bool isAdmin)
    {
        if (!isAdmin && campusEvent.OrganizerId != organizerId)
            throw AppException.Forbidden("You do not have permission to manage this event.");
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
