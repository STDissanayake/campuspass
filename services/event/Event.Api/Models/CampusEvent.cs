namespace Event.Api.Models;

public enum EventStatus
{
    Published,
    Cancelled,
}

public class CampusEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }
    public int Capacity { get; set; }
    public int BookedSeats { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Published;
    public Guid OrganizerId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
