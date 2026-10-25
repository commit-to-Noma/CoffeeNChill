using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Azure.Data.Tables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace CoffeeNChill.Gateway.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly TableClient _usersTableClient;
        private readonly IConfiguration _configuration;

        public AuthController(TableServiceClient tableServiceClient, IConfiguration configuration)
        {
            // Connects to the "Users" table in Azure Storage / Azurite and creates it if missing
            _usersTableClient = tableServiceClient.GetTableClient("Users");
            _usersTableClient.CreateIfNotExists();
            _configuration = configuration;
        }

        /// <summary>
        /// Registers a new user, hashes their password with BCrypt, and stores the record in Azure Table Storage.
        /// </summary>
        /// <param name="dto">Registration payload containing Email, Password, FullName, and Role ("Admin", "Staff", or "Customer").</param>
        /// <returns>Success or error message.</returns>
        [HttpPost("register")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            // Check if user already exists by querying across partitions using RowKey (Email)
            var existingQuery = _usersTableClient.QueryAsync<UserEntity>(filter: $"RowKey eq '{dto.Email}'");
            await foreach (var existing in existingQuery)
            {
                return BadRequest(new { message = "User with this email already exists." });
            }

            // Securely hash the password using BCrypt
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var userEntity = new UserEntity
            {
                PartitionKey = dto.Role, // Must be "Admin", "Staff", or "Customer"[cite: 1]
                RowKey = dto.Email,       // User email address[cite: 1]
                PasswordHash = passwordHash,
                FullName = dto.FullName,
                CreatedDate = DateTime.UtcNow
            };

            await _usersTableClient.AddEntityAsync(userEntity);
            return Ok(new { message = "User registered successfully." });
        }

        /// <summary>
        /// Validates user credentials against Azure Table Storage and returns a signed JWT Bearer token.
        /// </summary>
        /// <param name="dto">Login payload containing Email and Password.</param>
        /// <returns>Signed JWT token string and user profile details.</returns>
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            UserEntity? user = null;
            var queryResults = _usersTableClient.QueryAsync<UserEntity>(filter: $"RowKey eq '{dto.Email}'");

            await foreach (var match in queryResults)
            {
                user = match;
                break;
            }

            // Verify user existence and check password hash with BCrypt
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            // Generate signed JWT token containing Name, Email, and Role claims[cite: 2]
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Email, user.RowKey),
                new(ClaimTypes.Role, user.PartitionKey)
            };

            var jwtKey = _configuration["Jwt:Key"] ?? "SuperSecretKeyForCoffeeNChillGateway2026!";
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"] ?? "CoffeeNChillGateway",
                audience: _configuration["Jwt:Audience"] ?? "CoffeeNChillUsers",
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

            return Ok(new
            {
                token = tokenString,
                email = user.RowKey,
                role = user.PartitionKey,
                fullName = user.FullName
            });
        }
    }

    // Data Transfer Objects for Authentication
    public record RegisterDto(string Email, string Password, string FullName, string Role);
    public record LoginDto(string Email, string Password);
}