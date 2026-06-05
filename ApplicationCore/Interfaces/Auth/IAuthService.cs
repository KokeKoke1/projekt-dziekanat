using ApplicationCore.DTOs.Auth;

namespace ApplicationCore.Interfaces.Auth;

public interface IAuthService
{
    Task<TokenDto> RegisterAsync(RegisterDto dto);
    Task<TokenDto> LoginAsync(LoginDto dto);
    Task<TokenDto> RefreshAsync(RefreshTokenDto dto);
}
