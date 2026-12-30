using Booking.Api.Data;
using Booking.Api.Models;
using Microsoft.EntityFrameworkCore;
using BookingEntity = Booking.Api.Models.Booking;

namespace Booking.Api.Services;

public interface IBookingService
{
    Task<BookingDto> CreateAsync(Guid eventId, Guid userId, string bearerToken, CancellationToken ct = default);
    Task<BookingDto> CancelAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task<List<BookingDto>> GetMineAsync(Guid userId, CancellationToken ct = default);
}

public class BookingService : IBookingService
{
    private readonly BookingDbContext _db;
    private readonly IEventClient _events;

    public BookingService(BookingDbContext db, IEventClient events)
    {
        _db = db;
        _events = events;
    }

    public async Task<BookingDto> CreateAsync(Guid eventId, Guid userId, string bearerToken, CancellationToken ct = default)
    {
        var eventDetails = await _events.GetEventAsync(eventId, bearerToken)
                           ?? throw AppException.NotFound("Event not found.");

        var startsAt = ToUtc(eventDetails.StartsAt);
        if (string.Equals(eventDetails.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            throw AppException.BadRequest("Cancelled events cannot be booked.");
        if (startsAt <= DateTime.UtcNow)
            throw AppException.BadRequest("Events that have already started cannot be booked.");

        if (_db.Database.IsNpgsql())
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);

            // Serialize seat allocation by event across API instances, preventing concurrent overbooking.
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtext({eventId.ToString()}))", ct);

            var booking = await CreateConfirmedBookingAsync(eventDetails, startsAt, userId, ct);
            await transaction.CommitAsync(ct);
            return BookingDto.From(booking);
        }

        var inMemoryBooking = await CreateConfirmedBookingAsync(eventDetails, startsAt, userId, ct);
        return BookingDto.From(inMemoryBooking);
    }

    public async Task<BookingDto> CancelAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == id, ct)
                      ?? throw AppException.NotFound("Booking not found.");

        if (booking.UserId != userId)
            throw AppException.Forbidden("You do not have permission to cancel this booking.");
        if (booking.Status == BookingStatus.Cancelled)
            throw AppException.Conflict("Booking is already cancelled.");
        if (booking.EventStartsAt <= DateTime.UtcNow)
            throw AppException.BadRequest("Bookings cannot be cancelled after the event has started.");

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        // Week 3: publish booking.cancelled to Kafka.
        return BookingDto.From(booking);
    }

    public async Task<List<BookingDto>> GetMineAsync(Guid userId, CancellationToken ct = default)
    {
        var bookings = await _db.Bookings.AsNoTracking()
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(ct);
        return bookings.Select(BookingDto.From).ToList();
    }

    private async Task<BookingEntity> CreateConfirmedBookingAsync(
        EventDetails eventDetails, DateTime startsAt, Guid userId, CancellationToken ct)
    {
        if (await _db.Bookings.AnyAsync(
                b => b.EventId == eventDetails.Id && b.UserId == userId && b.Status == BookingStatus.Confirmed, ct))
            throw AppException.Conflict("You already have a confirmed booking for this event.");

        var confirmedBookings = await _db.Bookings.CountAsync(
            b => b.EventId == eventDetails.Id && b.Status == BookingStatus.Confirmed, ct);
        if (confirmedBookings >= eventDetails.Capacity)
            throw AppException.Conflict("Event is full");

        var booking = new BookingEntity
        {
            EventId = eventDetails.Id,
            UserId = userId,
            EventTitle = eventDetails.Title,
            EventStartsAt = startsAt,
            Status = BookingStatus.Confirmed,
            CreatedAt = DateTime.UtcNow,
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync(ct);

        // Week 3: publish booking.created to Kafka.
        return booking;
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
