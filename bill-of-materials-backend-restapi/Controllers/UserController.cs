using Microsoft.AspNetCore.Mvc;

namespace bill_of_materials_backend_restapi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UserController : ControllerBase
{
    private record DemoUser(
        string email,
        string UserPassword,
        int isActive,
        string UserAccessLevelName,
        string FirstName,
        string LastName
    );

    private static readonly List<DemoUser> Users = new()
    {
        new("admin@bom.com", "admin123", 1, "Administrator", "Admin", "1"),
        new("user@bom.com", "user123", 1, "User", "User", "1")
    };

    [HttpGet("{email}")]
    public IActionResult GetUserByEmail(string email)
    {
        var user = Users.FirstOrDefault(u =>
            u.email.Equals(email, StringComparison.OrdinalIgnoreCase));

        if (user is null) return NotFound();
        return Ok(user);
    }
}