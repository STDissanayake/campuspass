using Event.Api.Data;
using Event.Api.Models;
using Event.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Event.Tests;

public class EventServiceTests
{
    private static (EventService Service, EventDbContext Db) Create()
    {
        var options = new DbContextOptionsBuilder<EventDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new EventDbContext(options);
        return (new EventService(db), db);
    }

    private static CreateEventRequest NewEvent(string title = "Campus Festival", string venue = "Main Hall") =>
        new(title, "A campus event", venue, DateTime.UtcNow.AddDays(7), 100);

    private static UpdateEventRequest UpdateRequest(int capacity = 100) =>
        new("Updated Festival", "Updated description", "Updated Hall", DateTime.UtcNow.AddDays(10), capacity);

    [Fact]
    public async Task Create_SavesPublishedEvent()
    {
        var (service, db) = Create();
        var organizerId = Guid.NewGuid();

        var created = await service.CreateAsync(NewEvent(), organizerId);

        var saved = await db.Events.SingleAsync();
        Assert.Equal(EventStatus.Published, saved.Status);
        Assert.Equal(organizerId, saved.OrganizerId);
        Assert.Equal(0, saved.BookedSeats);
        Assert.Equal(100, created.RemainingSeats);
        Assert.Equal(DateTimeKind.Utc, saved.StartsAt.Kind);
        Assert.Equal(DateTimeKind.Utc, saved.CreatedAt.Kind);
    }

    [Fact]
    public async Task Create_RejectsPastStart()
    {
        var (service, _) = Create();
        var request = NewEvent() with { StartsAt = DateTime.UtcNow.AddMinutes(-1) };

        var ex = await Assert.ThrowsAsync<AppException>(() => service.CreateAsync(request, Guid.NewGuid()));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Update_ByAnotherOrganizerIsForbidden()
    {
        var (service, _) = Create();
        var created = await service.CreateAsync(NewEvent(), Guid.NewGuid());

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.UpdateAsync(created.Id, UpdateRequest(), Guid.NewGuid(), false));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task Update_ByAdminWorks()
    {
        var (service, _) = Create();
        var created = await service.CreateAsync(NewEvent(), Guid.NewGuid());

        var updated = await service.UpdateAsync(created.Id, UpdateRequest(), Guid.NewGuid(), true);

        Assert.Equal("Updated Festival", updated.Title);
    }

    [Fact]
    public async Task Update_RejectsCapacityBelowBookedSeats()
    {
        var (service, db) = Create();
        var ownerId = Guid.NewGuid();
        var created = await service.CreateAsync(NewEvent(), ownerId);
        var entity = await db.Events.SingleAsync();
        entity.BookedSeats = 12;
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.UpdateAsync(created.Id, UpdateRequest(11), ownerId, false));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Cancel_ThenSecondCancelConflicts()
    {
        var (service, _) = Create();
        var ownerId = Guid.NewGuid();
        var created = await service.CreateAsync(NewEvent(), ownerId);

        var cancelled = await service.CancelAsync(created.Id, ownerId, false);
        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.CancelAsync(created.Id, ownerId, false));

        Assert.Equal(EventStatus.Cancelled, cancelled.Status);
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Search_ExcludesCancelledAndPastEvents()
    {
        var (service, db) = Create();
        var ownerId = Guid.NewGuid();
        await service.CreateAsync(NewEvent("Available"), ownerId);
        var cancelled = await service.CreateAsync(NewEvent("Cancelled"), ownerId);
        await service.CancelAsync(cancelled.Id, ownerId, false);
        db.Events.Add(new CampusEvent
        {
            Title = "Past",
            Venue = "Old Hall",
            Description = "Past event",
            StartsAt = DateTime.UtcNow.AddDays(-1),
            Capacity = 10,
            OrganizerId = ownerId,
            Status = EventStatus.Published,
        });
        await db.SaveChangesAsync();

        var result = await service.SearchAsync(null, null, null, 1, 10);

        Assert.Equal(new[] { "Available" }, result.Items.Select(e => e.Title));
    }

    [Fact]
    public async Task Search_KeywordIsCaseInsensitiveForTitleAndVenue()
    {
        var (service, _) = Create();
        await service.CreateAsync(NewEvent("Robotics EXPO", "Auditorium"), Guid.NewGuid());
        await service.CreateAsync(NewEvent("Music Night", "WEST Quad"), Guid.NewGuid());

        var titleMatches = await service.SearchAsync("rObOtIcS", null, null, 1, 10);
        var venueMatches = await service.SearchAsync("west", null, null, 1, 10);

        Assert.Equal("Robotics EXPO", Assert.Single(titleMatches.Items).Title);
        Assert.Equal("Music Night", Assert.Single(venueMatches.Items).Title);
    }

    [Fact]
    public async Task Get_UnknownIdReturnsNotFound()
    {
        var (service, _) = Create();

        var ex = await Assert.ThrowsAsync<AppException>(() => service.GetAsync(Guid.NewGuid()));

        Assert.Equal(404, ex.StatusCode);
    }
}
