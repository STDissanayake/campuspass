using System.ComponentModel.DataAnnotations;

namespace Booking.Api.Models;

public record CreateBookingRequest([Required] Guid EventId);

public record EventDetails(Guid Id, string Title, DateTime StartsAt, int Capacity, string Status);

public record BookingDto(
    Guid Id,
    Guid EventId,
    Guid UserId,
    string EventTitle,
    DateTime EventStartsAt,
    BookingStatus Status,
    DateTime CreatedAt,
    DateTime? CancelledAt)
{
    public static BookingDto From(Booking booking) => new(
        booking.Id,
        booking.EventId,
        booking.UserId,
        booking.EventTitle,
        booking.EventStartsAt,
        booking.Status,
        booking.CreatedAt,
        booking.CancelledAt);
}

public class JwtSettings
{
    public string Issuer { get; set; } = "campuspass-identity";
    public string Audience { get; set; } = "campuspass";
    public string Secret { get; set; } = string.Empty;
}
