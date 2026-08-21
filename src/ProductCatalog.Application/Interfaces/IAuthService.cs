using ProductCatalog.Application.DTOs.Auth;

namespace ProductCatalog.Application.Interfaces;

public interface IAuthService
{
    Task<TokenResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default);
    Task<TokenResponseDto> RefreshTokenAsync(string accessToken, string refreshToken, CancellationToken cancellationToken = default);
}
