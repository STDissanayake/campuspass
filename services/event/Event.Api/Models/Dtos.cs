using System.ComponentModel.DataAnnotations;

namespace Event.Api.Models;

public record CreateEventRequest(
    [Required, MaxLength(150)] string Title,
    [Required, MaxLength(2000)] string Description,
    [Required, MaxLength(150)] string Venue,
    DateTime StartsAt,
    [Range(1, 10000)] int Capacity);

public record UpdateEventRequest(
    [Required, MaxLength(150)] string Title,
    [Required, MaxLength(2000)] string Description,
    [Required, MaxLength(150)] string Venue,
    DateTime StartsAt,
    [Range(1, 10000)] int Capacity);

public record EventDto(
    Guid Id,
    string Title,
    string Description,
    string Venue,
    DateTime StartsAt,
    int Capacity,
    int BookedSeats,
    int RemainingSeats,
    EventStatus Status,
    Guid OrganizerId,
    DateTime CreatedAt)
{
    public static EventDto From(CampusEvent campusEvent) => new(
        campusEvent.Id,
        campusEvent.Title,
        campusEvent.Description,
        campusEvent.Venue,
        campusEvent.StartsAt,
        campusEvent.Capacity,
        campusEvent.BookedSeats,
        campusEvent.Capacity - campusEvent.BookedSeats,
        campusEvent.Status,
        campusEvent.OrganizerId,
        campusEvent.CreatedAt);
}

public record PagedEventsDto(
    IReadOnlyList<EventDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public class JwtSettings
{
    public string Issuer { get; set; } = "campuspass-identity";
    public string Audience { get; set; } = "campuspass";
    public string Secret { get; set; } = string.Empty;
}

public static class Roles
{
    public const string Organizer = "Organizer";
    public const string Admin = "Admin";
}
