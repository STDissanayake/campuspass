using Identity.Api.Models;
using Identity.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users)
    {
        _users = users;
    }

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out var id)
            ? id
            : throw AppException.Unauthorized("Invalid token.");

    /// <summary>View my profile.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> GetMe(CancellationToken ct)
    {
        return Ok(await _users.GetAsync(CurrentUserId, ct));
    }

    /// <summary>Update my profile (ID-4).</summary>
    [HttpPut("me")]
    public async Task<ActionResult<UserDto>> UpdateMe(UpdateProfileRequest request, CancellationToken ct)
    {
        return Ok(await _users.UpdateProfileAsync(CurrentUserId, request, ct));
    }

    /// <summary>List all users (admin).</summary>
    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<List<UserDto>>> List(CancellationToken ct)
    {
        return Ok(await _users.ListAsync(ct));
    }

    /// <summary>Get one user (admin).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<UserDto>> Get(Guid id, CancellationToken ct)
    {
        return Ok(await _users.GetAsync(id, ct));
    }

    /// <summary>Change a user's role (ID-3).</summary>
    [HttpPut("{id:guid}/role")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<UserDto>> ChangeRole(Guid id, ChangeRoleRequest request, CancellationToken ct)
    {
        return Ok(await _users.ChangeRoleAsync(id, request, ct));
    }

    /// <summary>Delete a user (admin).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (id == CurrentUserId)
            throw AppException.BadRequest("You cannot delete your own account.");

        await _users.DeleteAsync(id, ct);
        return NoContent();
    }
}
