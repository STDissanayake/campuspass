using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Models;

public record RegisterRequest(
    [Required, EmailAddress, MaxLength(200)] string Email,
    [Required, MaxLength(100)] string FullName,
    [Required, MinLength(8), MaxLength(100)] string Password);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record UpdateProfileRequest(
    [Required, MaxLength(100)] string FullName);

public record ChangeRoleRequest(
    [Required] string Role);

public record UserDto(Guid Id, string Email, string FullName, string Role, DateTime CreatedAt)
{
    public static UserDto From(User u) => new(u.Id, u.Email, u.FullName, u.Role, u.CreatedAt);
}

public record AuthResponse(string Token, DateTime ExpiresAt, UserDto User);
