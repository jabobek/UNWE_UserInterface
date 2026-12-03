using AuthService.Data;
using AuthService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AuthService.Controllers;

[ApiController]
[Route("api/auth/users")]
[Authorize(Roles = "Administrator")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserRepository _users;
    private readonly long _defaultQuotaBytes;

    public UsersController(IUserRepository users, IConfiguration configuration)
    {
        _users = users;
        _defaultQuotaBytes = long.Parse(configuration["ModelStorage:QuotaBytes"] ?? "1073741824");
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserProfileDto>>> GetUsers()
    {
        IReadOnlyList<UserRecord> records = await _users.GetAllAsync();
        return Ok(records.Select(UserProfileDto.FromRecord));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserProfileDto>> GetUser(int id)
    {
        UserRecord? user = await _users.GetByIdAsync(id);
        return user is null ? NotFound() : Ok(UserProfileDto.FromRecord(user));
    }

    [HttpPost]
    public async Task<ActionResult<UserProfileDto>> CreateUser([FromBody] AdminCreateUserRequest request)
    {
        if (request.Role is not ("Administrator" or "User"))
        {
            return BadRequest(new { message = "Role must be 'Administrator' or 'User'." });
        }

        string email = request.Email.Trim().ToLowerInvariant();
        if (await _users.GetByEmailAsync(email) is not null)
        {
            return Conflict(new { message = "A user with this email already exists." });
        }

        string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 11);
        long quota = request.StorageQuotaBytes is > 0 ? request.StorageQuotaBytes.Value : _defaultQuotaBytes;

        int userId;
        try
        {
            userId = await _users.CreateUserAsync(
                email,
                passwordHash,
                request.FirstName,
                request.LastName,
                request.Role,
                quota,
                request.IsActive);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { message = "A user with this email already exists." });
        }

        UserRecord created = (await _users.GetByIdAsync(userId))!;
        return CreatedAtAction(nameof(GetUser), new { id = userId }, UserProfileDto.FromRecord(created));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserProfileDto>> UpdateUser(int id, [FromBody] AdminUpdateUserRequest request)
    {
        if (request.Role is not ("Administrator" or "User"))
        {
            return BadRequest(new { message = "Role must be 'Administrator' or 'User'." });
        }

        if (TryGetCurrentUserId(out int currentUserId) && currentUserId == id)
        {
            if (!request.IsActive || request.Role != "Administrator")
            {
                return BadRequest(new { message = "Administrators cannot deactivate or demote their own account." });
            }
        }

        bool updated = await _users.UpdateUserAsync(
            id,
            request.FirstName,
            request.LastName,
            request.Role,
            request.StorageQuotaBytes,
            request.IsActive);

        if (!updated)
        {
            return NotFound();
        }

        if (!request.IsActive)
        {
            await _users.RevokeAllUserRefreshTokensAsync(id);
        }

        UserRecord user = (await _users.GetByIdAsync(id))!;
        return Ok(UserProfileDto.FromRecord(user));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        if (TryGetCurrentUserId(out int currentUserId) && currentUserId == id)
        {
            return BadRequest(new { message = "Administrators cannot delete their own account." });
        }

        if (await _users.HasOwnedModelsAsync(id))
        {
            return Conflict(new { message = "Cannot delete a user who owns 3D models. Deactivate the account instead." });
        }

        bool deleted = await _users.DeleteUserAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        string? sub = User.FindFirst("sub")?.Value;
        return int.TryParse(sub, out userId);
    }
}
