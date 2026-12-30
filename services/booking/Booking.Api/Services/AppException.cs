namespace Booking.Api.Services;

/// <summary>An error that should be returned to the caller with a specific HTTP status.</summary>
public class AppException : Exception
{
    public int StatusCode { get; }

    public AppException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    public static AppException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
    public static AppException Forbidden(string message) => new(StatusCodes.Status403Forbidden, message);
    public static AppException Unauthorized(string message) => new(StatusCodes.Status401Unauthorized, message);
    public static AppException NotFound(string message) => new(StatusCodes.Status404NotFound, message);
    public static AppException BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);
}
