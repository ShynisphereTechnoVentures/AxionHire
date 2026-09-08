using AxiHire.Application.DTOs;

namespace AxiHire.Application.Interfaces;

public interface IAxiPassportService
{
    /// <summary>
    /// Retrieves or create for IAxiPassportService.
    /// </summary>
    Task<AxiPassportProfileDto> GetOrCreateAsync(
        Guid axiCoreUserId,
        string displayName,
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves by axi core user id for IAxiPassportService.
    /// </summary>
    Task<AxiPassportProfileDto?> GetByAxiCoreUserIdAsync(
        Guid axiCoreUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves data for IAxiPassportService.
    /// </summary>
    Task<AxiPassportProfileDto> SaveAsync(
        Guid axiCoreUserId,
        SaveAxiPassportProfileRequestDto request,
        CancellationToken cancellationToken = default);
}
