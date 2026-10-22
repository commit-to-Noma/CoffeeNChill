using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Azure.Data.Tables;
using CoffeeNChill.Functions.Properties.DTOs;
using CoffeeNChill.Functions.Properties.Interfaces;
using CoffeeNChill.Functions.Properties.Models;
using Microsoft.IdentityModel.Tokens;

namespace CoffeeNChill.Functions.Properties.Services
{
    public class AuthService : IAuthService
    {
        private readonly TableClient _usersTableClient;
        private readonly IConfiguration _configuration;

        public AuthService(IConfiguration configuration)
        {
            _configuration = configuration;
            string connectionString = _configuration["AzureWebJobsStorage"]
                ?? "UseDevelopmentStorage=true";

            _usersTableClient = new TableClient(connectionString, "Users");
            _usersTableClient.CreateIfNotExists();
        }

        public async Task<bool> RegisterAsync(RegisterRequestDto registerDto)
        {
            string email = registerDto.Email.ToLowerInvariant().Trim();
            string role = NormalizeRole(registerDto.Role);

            var existingUser = await _usersTableClient.GetEntityIfExistsAsync<UserEntity>(role, email);
            if (existingUser.HasValue)
            {
                return false;
            }

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password);

            var userEntity = new UserEntity
            {
                PartitionKey = role,
                RowKey = email,
                PasswordHash = passwordHash,
                FullName = registerDto.FullName.Trim(),
                CreatedDate = DateTime.UtcNow
            };

            await _usersTableClient.UpsertEntityAsync(userEntity);
            return true;
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginRequestDto loginDto)
        {
            string email = loginDto.Email.ToLowerInvariant().Trim();
            string[] roles = { "Admin", "Staff", "Customer" };
            UserEntity? user = null;

            foreach (var role in roles)
            {
                var response = await _usersTableClient.GetEntityIfExistsAsync<UserEntity>(role, email);
                if (response.HasValue)
                {
                    user = response.Value;
                    break;
                }
            }

            if (user == null) return null;

            bool isValidPassword = BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash);
            if (!isValidPassword) return null;

            return GenerateJwtToken(user);
        }

        private AuthResponseDto GenerateJwtToken(UserEntity user)
        {
            var jwtSecret = _configuration["Jwt:Secret"] ?? "CoffeeNChill_Super_Secret_Key_32_Bytes_Long!";
            var jwtIssuer = _configuration["Jwt:Issuer"] ?? "CoffeeNChillAPI";
            var jwtAudience = _configuration["Jwt:Audience"] ?? "CoffeeNChillClients";

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.RowKey),
                new Claim(ClaimTypes.Role, user.PartitionKey),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var expiration = DateTime.UtcNow.AddHours(2);

            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtAudience,
                claims: claims,
                expires: expiration,
                signingCredentials: credentials);

            string tokenString = new JwtSecurityTokenHandler().WriteToken(token);

            return new AuthResponseDto
            {
                Token = tokenString,
                Email = user.RowKey,
                Role = user.PartitionKey,
                Expiration = expiration
            };
        }

        private static string NormalizeRole(string role)
        {
            return role.ToLowerInvariant() switch
            {
                "admin" => "Admin",
                "staff" => "Staff",
                _ => "Customer"
            };
        }
    }
}