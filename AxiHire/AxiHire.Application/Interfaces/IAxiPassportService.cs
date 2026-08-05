using AxiHire.Application.DTOs;

namespace AxiHire.Application.Interfaces;

public interface IAxiPassportService
{
    Task<AxiPassportProfileDto> GetOrCreateAsync(
        Guid axiCoreUserId,
        string displayName,
        string email,
        CancellationToken cancellationToken = default);

    Task<AxiPassportProfileDto?> GetByAxiCoreUserIdAsync(
        Guid axiCoreUserId,
        CancellationToken cancellationToken = default);

    Task<AxiPassportProfileDto> SaveAsync(
        Guid axiCoreUserId,
        SaveAxiPassportProfileRequestDto request,
        CancellationToken cancellationToken = default);
}
