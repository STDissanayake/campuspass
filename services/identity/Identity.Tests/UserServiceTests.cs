using System.IdentityModel.Tokens.Jwt;
using Identity.Api.Data;
using Identity.Api.Models;
using Identity.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Identity.Tests;

public class UserServiceTests
{
    private static readonly JwtSettings Jwt = new()
    {
        Secret = "unit-test-secret-that-is-long-enough-32+chars",
        ExpiryMinutes = 5,
    };

    private class FakePublisher : IEventPublisher
    {
        public List<(string Topic, string Key)> Sent { get; } = new();

        public Task PublishAsync(string topic, string key, object payload, CancellationToken ct = default)
        {
            Sent.Add((topic, key));
            return Task.CompletedTask;
        }
    }

    // Each test gets its own empty in-memory database.
    private static (UserService Service, IdentityDbContext Db, FakePublisher Events) Create()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new IdentityDbContext(options);
        var events = new FakePublisher();
        return (new UserService(db, new TokenService(Jwt), events), db, events);
    }

    private static RegisterRequest NewUser(string email = "sam@campus.lk") =>
        new(email, "Sam Perera", "Password123");

    // ---- ID-1 Register ----------------------------------------------------

    [Fact]
    public async Task Register_CreatesStudent_WithHashedPassword()
    {
        var (service, db, _) = Create();

        var result = await service.RegisterAsync(NewUser());

        var saved = await db.Users.SingleAsync();
        Assert.Equal(Roles.Student, saved.Role);
        Assert.NotEqual("Password123", saved.PasswordHash);
        Assert.Equal(saved.Id, result.User.Id);
        Assert.False(string.IsNullOrEmpty(result.Token));
    }

    [Fact]
    public async Task Register_NormalisesEmailToLowerCase()
    {
        var (service, db, _) = Create();

        await service.RegisterAsync(NewUser("Sam@Campus.LK"));

        Assert.Equal("sam@campus.lk", (await db.Users.SingleAsync()).Email);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ThrowsConflict()
    {
        var (service, _, _) = Create();
        await service.RegisterAsync(NewUser());

        var ex = await Assert.ThrowsAsync<AppException>(() => service.RegisterAsync(NewUser("SAM@campus.lk")));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Register_PublishesUserRegisteredEvent()
    {
        var (service, _, events) = Create();

        var result = await service.RegisterAsync(NewUser());

        var sent = Assert.Single(events.Sent);
        Assert.Equal("user.registered", sent.Topic);
        Assert.Equal(result.User.Id.ToString(), sent.Key);
    }

    // ---- ID-2 Login -------------------------------------------------------

    [Fact]
    public async Task Login_CorrectPassword_ReturnsTokenWithRoleClaim()
    {
        var (service, _, _) = Create();
        await service.RegisterAsync(NewUser());

        var result = await service.LoginAsync(new LoginRequest("sam@campus.lk", "Password123"));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Equal("Student", jwt.Claims.First(c => c.Type == "role").Value);
        Assert.Equal(result.User.Id.ToString(), jwt.Subject);
        Assert.True(result.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_WrongPassword_ThrowsUnauthorized()
    {
        var (service, _, _) = Create();
        await service.RegisterAsync(NewUser());

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.LoginAsync(new LoginRequest("sam@campus.lk", "wrong-password")));

        Assert.Equal(401, ex.StatusCode);
    }

    [Fact]
    public async Task Login_UnknownEmail_ThrowsSameUnauthorizedMessage()
    {
        var (service, _, _) = Create();
        await service.RegisterAsync(NewUser());

        var wrongPassword = await Assert.ThrowsAsync<AppException>(
            () => service.LoginAsync(new LoginRequest("sam@campus.lk", "nope")));
        var unknownEmail = await Assert.ThrowsAsync<AppException>(
            () => service.LoginAsync(new LoginRequest("nobody@campus.lk", "Password123")));

        Assert.Equal(wrongPassword.Message, unknownEmail.Message);
    }

    // ---- ID-3 Change role -------------------------------------------------

    [Fact]
    public async Task ChangeRole_ValidRole_UpdatesUser()
    {
        var (service, db, _) = Create();
        var registered = await service.RegisterAsync(NewUser());

        var updated = await service.ChangeRoleAsync(registered.User.Id, new ChangeRoleRequest(Roles.Organizer));

        Assert.Equal(Roles.Organizer, updated.Role);
        Assert.Equal(Roles.Organizer, (await db.Users.SingleAsync()).Role);
    }

    [Fact]
    public async Task ChangeRole_InvalidRole_ThrowsBadRequest()
    {
        var (service, _, _) = Create();
        var registered = await service.RegisterAsync(NewUser());

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.ChangeRoleAsync(registered.User.Id, new ChangeRoleRequest("SuperUser")));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task ChangeRole_UnknownUser_ThrowsNotFound()
    {
        var (service, _, _) = Create();

        var ex = await Assert.ThrowsAsync<AppException>(
            () => service.ChangeRoleAsync(Guid.NewGuid(), new ChangeRoleRequest(Roles.Organizer)));

        Assert.Equal(404, ex.StatusCode);
    }

    // ---- ID-4 Update profile ----------------------------------------------

    [Fact]
    public async Task UpdateProfile_ChangesNameAndTrimsSpaces()
    {
        var (service, _, _) = Create();
        var registered = await service.RegisterAsync(NewUser());

        var updated = await service.UpdateProfileAsync(registered.User.Id, new UpdateProfileRequest("  Samu K  "));

        Assert.Equal("Samu K", updated.FullName);
    }

    // ---- Delete / list ----------------------------------------------------

    [Fact]
    public async Task Delete_RemovesUser()
    {
        var (service, db, _) = Create();
        var registered = await service.RegisterAsync(NewUser());

        await service.DeleteAsync(registered.User.Id);

        Assert.Empty(await db.Users.ToListAsync());
    }

    [Fact]
    public async Task List_ReturnsAllUsers()
    {
        var (service, _, _) = Create();
        await service.RegisterAsync(NewUser("a@campus.lk"));
        await service.RegisterAsync(NewUser("b@campus.lk"));

        var users = await service.ListAsync();

        Assert.Equal(2, users.Count);
    }
}
