using AxiPlus.Application.DTOs.CareerLifecycle;
namespace AxiPlus.Application.Interfaces;
public interface ICareerLifecycleService
{
    /// <summary>
    /// Performs the opportunities operation for ICareerLifecycleService.
    /// </summary>
    Task<List<OpportunityDto>> OpportunitiesAsync(string kind, CancellationToken ct = default); /// <summary>
                                                                                                /// Saves opportunity for ICareerLifecycleService.
                                                                                                /// </summary>
    Task<Guid> SaveOpportunityAsync(string kind, Guid? id, SaveOpportunityDto dto, CancellationToken ct = default); /// <summary>
                                                                                                                    /// Applies data for ICareerLifecycleService.
                                                                                                                    /// </summary>
    Task<CareerApplicationDto> ApplyAsync(Guid userId, string kind, Guid opportunityId, CancellationToken ct = default); /// <summary>
                                                                                                                         /// Performs the my applications operation for ICareerLifecycleService.
                                                                                                                         /// </summary>
    Task<List<CareerApplicationDto>> MyApplicationsAsync(Guid userId, CancellationToken ct = default); /// <summary>
                                                                                                       /// Updates application for ICareerLifecycleService.
                                                                                                       /// </summary>
    Task<CareerApplicationDto?> UpdateApplicationAsync(string kind, Guid id, UpdateCareerApplicationDto dto, CancellationToken ct = default); /// <summary>
                                                                                                                                              /// Performs the issue certificate operation for ICareerLifecycleService.
                                                                                                                                              /// </summary>
    Task<CertificateDto> IssueCertificateAsync(IssueCertificateDto dto, CancellationToken ct = default); /// <summary>
                                                                                                         /// Performs the my certificates operation for ICareerLifecycleService.
                                                                                                         /// </summary>
    Task<List<CertificateDto>> MyCertificatesAsync(Guid userId, CancellationToken ct = default); /// <summary>
                                                                                                 /// Verifies data for ICareerLifecycleService.
                                                                                                 /// </summary>
    Task<CertificateDto?> VerifyAsync(string code, CancellationToken ct = default);
}