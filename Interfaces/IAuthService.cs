using CoffeeNChill.Functions.Properties.DTOs;

namespace CoffeeNChill.Functions.Properties.Interfaces
{
    public interface IAuthService
    {
        Task<bool> RegisterAsync(RegisterRequestDto registerDto);
        Task<AuthResponseDto?> LoginAsync(LoginRequestDto loginDto);
    }
}