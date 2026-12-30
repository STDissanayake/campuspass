using Booking.Api.Data;
using Booking.Api.Models;
using Booking.Api.Services;
using Microsoft.EntityFrameworkCore;
using BookingEntity = Booking.Api.Models.Booking;

namespace Booking.Tests;

public class BookingServiceTests
{
    private sealed class FakeEventClient : IEventClient
    {
        public Dictionary<Guid, EventDetails> Events { get; } = new();

        public Task<EventDetails?> GetEventAsync(Guid eventId, string bearerToken) =>
            Task.FromResult(Events.TryGetValue(eventId, out var eventDetails) ? eventDetails : null);
    }

    private static (BookingService Service, BookingDbContext Db, FakeEventClient Events) Create()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new BookingDbContext(options);
        var events = new FakeEventClient();
        return (new BookingService(db, events), db, events);
    }

    private static EventDetails NewEvent(Guid? id = null, int capacity = 10, string status = "Published", DateTime? startsAt = null) =>
        new(id ?? Guid.NewGuid(), "Campus Festival", startsAt ?? DateTime.UtcNow.AddDays(7), capacity, status);

    [Fact]
    public async Task Create_SavesConfirmedBookingWithEventSnapshot()
    {
        var (service, db, events) = Create();
        var eventDetails = NewEvent();
        events.Events.Add(eventDetails.Id, eventDetails);
        var userId = Guid.NewGuid();

        var created = await service.CreateAsync(eventDetails.Id, userId, "Bearer test-token");

        var saved = await db.Bookings.SingleAsync();
        Assert.Equal(BookingStatus.Confirmed, saved.Status);
        Assert.Equal(userId, saved.UserId);
        Assert.Equal(eventDetails.Id, saved.EventId);
        Assert.Equal(eventDetails.Title, created.EventTitle);
        Assert.Equal(DateTimeKind.Utc, saved.EventStartsAt.Kind);
    }

    [Fact]
    public async Task Create_EventNotFoundReturns404()
    {
        var (service, _, _) = Create();

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.CreateAsync(Guid.NewGuid(), Guid.NewGuid(), "Bearer test-token"));

        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task Create_CancelledEventReturns400()
    {
        var (service, _, events) = Create();
        var eventDetails = NewEvent(status: "Cancelled");
        events.Events.Add(eventDetails.Id, eventDetails);

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.CreateAsync(eventDetails.Id, Guid.NewGuid(), "Bearer test-token"));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Create_StartedEventReturns400()
    {
        var (service, _, events) = Create();
        var eventDetails = NewEvent(startsAt: DateTime.UtcNow.AddMinutes(-1));
        events.Events.Add(eventDetails.Id, eventDetails);

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.CreateAsync(eventDetails.Id, Guid.NewGuid(), "Bearer test-token"));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Create_DuplicateConfirmedBookingReturns409()
    {
        var (service, _, events) = Create();
        var eventDetails = NewEvent();
        events.Events.Add(eventDetails.Id, eventDetails);
        var userId = Guid.NewGuid();
        await service.CreateAsync(eventDetails.Id, userId, "Bearer test-token");

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.CreateAsync(eventDetails.Id, userId, "Bearer test-token"));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Create_FullEventReturns409()
    {
        var (service, _, events) = Create();
        var eventDetails = NewEvent(capacity: 1);
        events.Events.Add(eventDetails.Id, eventDetails);
        await service.CreateAsync(eventDetails.Id, Guid.NewGuid(), "Bearer test-token");

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.CreateAsync(eventDetails.Id, Guid.NewGuid(), "Bearer test-token"));

        Assert.Equal(409, ex.StatusCode);
        Assert.Equal("Event is full", ex.Message);
    }

    [Fact]
    public async Task Cancel_ThenBookingAgainWorks()
    {
        var (service, db, events) = Create();
        var eventDetails = NewEvent(capacity: 1);
        events.Events.Add(eventDetails.Id, eventDetails);
        var userId = Guid.NewGuid();
        var first = await service.CreateAsync(eventDetails.Id, userId, "Bearer test-token");

        var cancelled = await service.CancelAsync(first.Id, userId);
        var second = await service.CreateAsync(eventDetails.Id, userId, "Bearer test-token");

        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);
        Assert.NotNull(cancelled.CancelledAt);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(2, await db.Bookings.CountAsync());
    }

    [Fact]
    public async Task Cancel_ByAnotherUserReturns403()
    {
        var (service, _, events) = Create();
        var eventDetails = NewEvent();
        events.Events.Add(eventDetails.Id, eventDetails);
        var booking = await service.CreateAsync(eventDetails.Id, Guid.NewGuid(), "Bearer test-token");

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.CancelAsync(booking.Id, Guid.NewGuid()));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task Cancel_TwiceReturns409()
    {
        var (service, _, events) = Create();
        var eventDetails = NewEvent();
        events.Events.Add(eventDetails.Id, eventDetails);
        var userId = Guid.NewGuid();
        var booking = await service.CreateAsync(eventDetails.Id, userId, "Bearer test-token");
        await service.CancelAsync(booking.Id, userId);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.CancelAsync(booking.Id, userId));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Cancel_AfterEventStartsReturns400()
    {
        var (service, db, _) = Create();
        var booking = new BookingEntity
        {
            EventId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            EventTitle = "Started event",
            EventStartsAt = DateTime.UtcNow.AddMinutes(-1),
            Status = BookingStatus.Confirmed,
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<AppException>(() => service.CancelAsync(booking.Id, booking.UserId));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyCallerBookingsNewestFirst()
    {
        var (service, db, _) = Create();
        var userId = Guid.NewGuid();
        var older = NewBooking(userId, DateTime.UtcNow.AddHours(-2));
        var newer = NewBooking(userId, DateTime.UtcNow.AddHours(-1));
        var anotherUsers = NewBooking(Guid.NewGuid(), DateTime.UtcNow);
        db.Bookings.AddRange(older, newer, anotherUsers);
        await db.SaveChangesAsync();

        var result = await service.GetMineAsync(userId);

        Assert.Equal(new[] { newer.Id, older.Id }, result.Select(booking => booking.Id));
    }

    private static BookingEntity NewBooking(Guid userId, DateTime createdAt) => new()
    {
        UserId = userId,
        EventId = Guid.NewGuid(),
        EventTitle = "Campus Festival",
        EventStartsAt = DateTime.UtcNow.AddDays(3),
        CreatedAt = createdAt,
    };
}
