using System.Security.Claims;
using FluentValidation;
using ProductCatalog.Application.DTOs.Auth;
using ProductCatalog.Application.Interfaces;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly IValidator<LoginRequestDto> _loginValidator;

    public AuthService(
        IUnitOfWork unitOfWork,
        ITokenService tokenService,
        IValidator<LoginRequestDto> loginValidator)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _loginValidator = loginValidator;
    }

    public async Task<TokenResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default)
    {
        var validationResult = await _loginValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            throw new BadRequestException("Validation failed.", errors);
        }

        var user = await _unitOfWork.Users.GetByUsernameAsync(dto.Username, cancellationToken)
            ?? throw new UnauthorizedException("Invalid username or password.");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid username or password.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username)
        };

        var accessToken = _tokenService.GenerateAccessToken(claims);
        var refreshToken = _tokenService.GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);

        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new TokenResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            Expiration = DateTime.UtcNow.AddMinutes(30)
        };
    }

    public async Task<TokenResponseDto> RefreshTokenAsync(string accessToken, string refreshToken, CancellationToken cancellationToken = default)
    {
        var principal = _tokenService.GetPrincipalFromExpiredToken(accessToken);
        var username = principal.Identity?.Name
            ?? throw new UnauthorizedException("Invalid token.");

        var user = await _unitOfWork.Users.GetByUsernameAsync(username, cancellationToken)
            ?? throw new UnauthorizedException("Invalid token.");

        if (user.RefreshToken != refreshToken || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            throw new UnauthorizedException("Invalid or expired refresh token.");

        var newAccessToken = _tokenService.GenerateAccessToken(principal.Claims);
        var newRefreshToken = _tokenService.GenerateRefreshToken();

        user.RefreshToken = newRefreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);

        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new TokenResponseDto
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            Expiration = DateTime.UtcNow.AddMinutes(30)
        };
    }
}
