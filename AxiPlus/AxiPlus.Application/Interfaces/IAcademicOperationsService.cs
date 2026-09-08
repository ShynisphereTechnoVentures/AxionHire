using AxiPlus.Application.DTOs.AcademicOperations;

namespace AxiPlus.Application.Interfaces;

public interface IAcademicOperationsService
{
    /// <summary>
    /// Retrieves data for IAcademicOperationsService.
    /// </summary>
    Task<AcademicOperationsDto?> GetAsync(Guid actorId, bool isAdmin, Guid studentId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Performs the transition operation for IAcademicOperationsService.
    /// </summary>
    Task<AcademicStateHistoryDto> TransitionAsync(Guid actorId, bool isAdmin, Guid studentId, TransitionAcademicStateDto request, CancellationToken cancellationToken = default);
    /// <summary>
    /// Adds review for IAcademicOperationsService.
    /// </summary>
    Task<PerformanceReviewDto> AddReviewAsync(Guid actorId, bool isAdmin, Guid studentId, SavePerformanceReviewDto request, CancellationToken cancellationToken = default);
    /// <summary>
    /// Creates recovery plan for IAcademicOperationsService.
    /// </summary>
    Task<RecoveryPlanDto> CreateRecoveryPlanAsync(Guid actorId, bool isAdmin, Guid studentId, SaveRecoveryPlanDto request, CancellationToken cancellationToken = default);
    /// <summary>
    /// Updates recovery status for IAcademicOperationsService.
    /// </summary>
    Task<RecoveryPlanDto?> UpdateRecoveryStatusAsync(Guid actorId, bool isAdmin, Guid planId, UpdateRecoveryPlanStatusDto request, CancellationToken cancellationToken = default);
    /// <summary>
    /// Performs the reallocate operation for IAcademicOperationsService.
    /// </summary>
    Task<ReallocationHistoryDto> ReallocateAsync(Guid actorId, Guid studentId, ReallocateStudentDto request, CancellationToken cancellationToken = default);
}
