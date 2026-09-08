using AxiForge.Application.DTOs.Launch;

namespace AxiForge.Application.Interfaces;

public interface ILaunchTokenService
{
    /// <summary>
    /// Validates data for ILaunchTokenService.
    /// </summary>
    LaunchValidationResponseDto Validate(string token);
}
