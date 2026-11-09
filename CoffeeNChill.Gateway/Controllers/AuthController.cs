
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Azure;
using Azure.Data.Tables;
using CoffeeNChill.Gateway.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace CoffeeNChill.Gateway.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly TableClient _usersTableClient;
    private readonly IConfiguration _configuration;

    public AuthController(
        TableServiceClient tableServiceClient,
        IConfiguration configuration)
    {
        _usersTableClient = tableServiceClient.GetTableClient("Users");
        _configuration = configuration;
    }

    /// <summary>
    /// Registers a customer with a securely hashed password.
    /// Public registration cannot create Admin or Staff accounts.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterDto dto,
        CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        // Escape the email safely when constructing the OData filter.
        var filter = TableClient.CreateQueryFilter(
            $"RowKey eq {email}");

        await _usersTableClient.CreateIfNotExistsAsync(ct);

        await foreach (var existing in _usersTableClient.QueryAsync<UserEntity>(
            filter: filter,
            maxPerPage: 1,
            cancellationToken: ct))
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        var user = new UserEntity
        {
            PartitionKey = "Customer",
            RowKey = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            FullName = dto.FullName.Trim(),
            CreatedDate = DateTimeOffset.UtcNow
        };

        try
        {
            await _usersTableClient.AddEntityAsync(user, ct);
        }
        catch (RequestFailedException ex) when (ex.Status == 409)
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        return StatusCode(StatusCodes.Status201Created, new
        {
            message = "User registered successfully.",
            email,
            role = user.PartitionKey
        });
    }

    /// <summary>
    /// Validates credentials and returns a signed JWT.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login(
        [FromBody] LoginDto dto,
        CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        var filter = TableClient.CreateQueryFilter(
            $"RowKey eq {email}");

        UserEntity? user = null;

        await foreach (var match in _usersTableClient.QueryAsync<UserEntity>(
            filter: filter,
            maxPerPage: 1,
            cancellationToken: ct))
        {
            user = match;
            break;
        }

        if (user is null ||
            !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        // Do not use a hardcoded fallback signing key.
        var jwtKey = _configuration["Jwt:Key"];

        if (string.IsNullOrWhiteSpace(jwtKey) ||
            Encoding.UTF8.GetByteCount(jwtKey) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key must be configured and contain at least 32 bytes.");
        }

        var issuer = _configuration["Jwt:Issuer"];
        var audience = _configuration["Jwt:Audience"];

        if (string.IsNullOrWhiteSpace(issuer) ||
            string.IsNullOrWhiteSpace(audience))
        {
            throw new InvalidOperationException(
                "Jwt:Issuer and Jwt:Audience must be configured.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.RowKey),
            new(ClaimTypes.Role, user.PartitionKey)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey));

        var credentials = new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256);

        var expiresAt = DateTime.UtcNow.AddHours(2);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler()
            .WriteToken(token);

        return Ok(new
        {
            token = tokenString,
            tokenType = "Bearer",
            expiresAt,
            email = user.RowKey,
            role = user.PartitionKey,
            fullName = user.FullName
        });
    }
}

public class RegisterDto
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;
}

public class LoginDto
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

