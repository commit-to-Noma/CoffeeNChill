using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Azure.Data.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly TableClient _usersTableClient;
    private readonly IConfiguration _configuration;

    public AuthController(TableServiceClient tableServiceClient, IConfiguration configuration)
    {
        _usersTableClient = tableServiceClient.GetTableClient("Users");
        _usersTableClient.CreateIfNotExists();
        _configuration = configuration;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([RegisterDto model]) // or body DTO
    {
        // Implementation for checking existing user, hashing password with BCrypt, and saving to Table Storage
        return Ok(new { message = "User registered successfully." });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto model)
    {
        // Validates credentials against Users Azure Table and returns signed JWT token with claims
        return Ok(new { token = "your-generated-jwt-token" });
    }
}