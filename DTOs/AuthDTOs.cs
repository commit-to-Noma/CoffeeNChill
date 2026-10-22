using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Functions.Properties.DTOs
{
    public class RegisterRequestDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = default!;

        [Required, MinLength(6)]
        public string Password { get; set; } = default!;

        [Required]
        public string FullName { get; set; } = default!;

        [Required]
        public string Role { get; set; } = "Customer";
    }

    public class LoginRequestDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = default!;

        [Required]
        public string Password { get; set; } = default!;
    }

    public class AuthResponseDto
    {
        public string Token { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string Role { get; set; } = default!;
        public DateTime Expiration { get; set; }
    }
}