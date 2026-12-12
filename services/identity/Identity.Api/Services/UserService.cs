using Identity.Api.Data;
using Identity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Services;

public interface IUserService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<List<UserDto>> ListAsync(CancellationToken ct = default);
    Task<UserDto> UpdateProfileAsync(Guid id, UpdateProfileRequest request, CancellationToken ct = default);
    Task<UserDto> ChangeRoleAsync(Guid id, ChangeRoleRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public class UserService : IUserService
{
    private readonly IdentityDbContext _db;
    private readonly ITokenService _tokens;
    private readonly IEventPublisher _events;

    public UserService(IdentityDbContext db, ITokenService tokens, IEventPublisher events)
    {
        _db = db;
        _tokens = tokens;
        _events = events;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw AppException.Conflict("An account with this email already exists.");

        var user = new User
        {
            Email = email,
            FullName = request.FullName.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = Roles.Student, // everyone starts as a student; only an admin can promote
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        await _events.PublishAsync("user.registered", user.Id.ToString(),
            new { user.Id, user.Email, user.FullName, user.Role, OccurredAt = DateTime.UtcNow }, ct);

        var (token, expires) = _tokens.CreateToken(user);
        return new AuthResponse(token, expires, UserDto.From(user));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        // Same message for "no such user" and "wrong password" so attackers can't probe emails.
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw AppException.Unauthorized("Invalid email or password.");

        var (token, expires) = _tokens.CreateToken(user);
        return new AuthResponse(token, expires, UserDto.From(user));
    }

    public async Task<UserDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw AppException.NotFound("User not found.");
        return UserDto.From(user);
    }

    public async Task<List<UserDto>> ListAsync(CancellationToken ct = default)
    {
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.CreatedAt).ToListAsync(ct);
        return users.Select(UserDto.From).ToList();
    }

    public async Task<UserDto> UpdateProfileAsync(Guid id, UpdateProfileRequest request, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw AppException.NotFound("User not found.");

        user.FullName = request.FullName.Trim();
        await _db.SaveChangesAsync(ct);
        return UserDto.From(user);
    }

    public async Task<UserDto> ChangeRoleAsync(Guid id, ChangeRoleRequest request, CancellationToken ct = default)
    {
        if (!Roles.IsValid(request.Role))
            throw AppException.BadRequest($"Role must be one of: {string.Join(", ", Roles.All)}.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw AppException.NotFound("User not found.");

        user.Role = request.Role;
        await _db.SaveChangesAsync(ct);
        return UserDto.From(user);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw AppException.NotFound("User not found.");

        _db.Users.Remove(user);
        await _db.SaveChangesAsync(ct);
    }
}
