using Application.DTOs;
using Application.DTOs.ValidationDto;

namespace Application.Contracts.InfrastructureContracts
{
    public interface IAuthService
    {
        Task<RegisterResult> RegisterAsync(RegisterDto registerDto);
        Task<LoginResult> LoginAsync(LoginDto loginDTO);
        Task<TokenResponse?> RefreshTokensAsync(RefreshTokenRequestDto request);
    }
}
