using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace bill_of_materials_backend_restapi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UserController : ControllerBase
{
    public class DemoUser
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = "";

        [JsonPropertyName("UserPassword")]
        public string UserPassword { get; set; } = "";

        [JsonPropertyName("isActive")]
        public int IsActive { get; set; }

        [JsonPropertyName("UserAccessLevelName")]
        public string UserAccessLevelName { get; set; } = "";

        [JsonPropertyName("FirstName")]
        public string FirstName { get; set; } = "";

        [JsonPropertyName("LastName")]
        public string LastName { get; set; } = "";
    }

    private static readonly List<DemoUser> Users = new()
    {
        new DemoUser
        {
            Email = "admin@bom.com",
            UserPassword = "admin123",
            IsActive = 1,
            UserAccessLevelName = "Administrator",
            FirstName = "admin",
            LastName = "1"
        },
        new DemoUser
        {
            Email = "user@bom.com",
            UserPassword = "user123",
            IsActive = 1,
            UserAccessLevelName = "User",
            FirstName = "user",
            LastName = "1"
        }
    };

    [HttpGet("{email}")]
    public IActionResult GetUserByEmail(string email)
    {
        var user = Users.FirstOrDefault(u =>
            u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));

        if (user is null) return NotFound();
        return Ok(user);
    }
}