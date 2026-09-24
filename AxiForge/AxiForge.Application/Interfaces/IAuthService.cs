using AxiForge.Application.DTOs.Auth;

namespace AxiForge.Application.Interfaces;

public interface IAuthService
{
    Task<bool> CompletePasswordResetAsync(CompletePasswordResetRequestDto request, CancellationToken cancellationToken);

    /// <summary>
    /// Authenticates data for IAuthService.
    /// </summary>
    Task<AuthResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken);

    /// <summary>
    /// Registers data for IAuthService.
    /// </summary>
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken);

    /// <summary>
    /// Authenticates from launch for IAuthService.
    /// </summary>
    Task<AuthResponseDto?> LoginFromLaunchAsync(string token, CancellationToken cancellationToken);

    /// <summary>
    /// Performs the request password reset operation for IAuthService.
    /// </summary>
    Task<bool> RequestPasswordResetAsync(PasswordResetRequestDto request, CancellationToken cancellationToken);

    /// <summary>
    /// Resets first login password for IAuthService.
    /// </summary>
    Task<bool> ResetFirstLoginPasswordAsync(FirstLoginPasswordResetRequestDto request, CancellationToken cancellationToken);

    /// <summary>
    /// Performs the confirm email operation for IAuthService.
    /// </summary>
    Task<bool> ConfirmEmailAsync(ConfirmEmailRequestDto request, CancellationToken cancellationToken);

    /// <summary>
    /// Performs the resend email confirmation operation for IAuthService.
    /// </summary>
    Task<bool> ResendEmailConfirmationAsync(ResendEmailConfirmationRequestDto request, CancellationToken cancellationToken);
}
