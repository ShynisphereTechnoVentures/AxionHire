using AxiHire.Application.DTOs;

namespace AxiHire.Application.Interfaces;

public interface IHiringWorkflowService
{
    Task<IReadOnlyList<JobPostingDto>> GetEmployerJobsAsync(Guid organizationId, CancellationToken cancellationToken);
    Task<HiringWorkflowResult<JobPostingDto>> CreateJobAsync(Guid organizationId, CreateJobPostingRequestDto request, CancellationToken cancellationToken);
    Task<HiringWorkflowResult<JobPostingDto>> CloseJobAsync(Guid organizationId, Guid jobId, CloseJobPostingRequestDto request, CancellationToken cancellationToken);
    Task<IReadOnlyList<JobApplicationDto>> GetApplicationsAsync(Guid? organizationId, Guid? candidateId, Guid? jobId, string? status, CancellationToken cancellationToken);
    Task<HiringWorkflowResult<JobApplicationDto>> UpdateApplicationStatusAsync(Guid organizationId, Guid applicationId, string actorName, UpdateApplicationStatusRequestDto request, CancellationToken cancellationToken);
    Task<HiringWorkflowResult<JobApplicationDto>> ScheduleInterviewAsync(Guid organizationId, Guid applicationId, string actorName, ScheduleInterviewRequestDto request, CancellationToken cancellationToken);
    Task<HiringWorkflowResult<JobApplicationDto>> UpdateInterviewAsync(Guid applicationId, Guid? organizationId, Guid? candidateId, string actorRole, string actorName, UpdateInterviewStatusRequestDto request, CancellationToken cancellationToken);
    Task<HiringWorkflowResult<JobApplicationDto>> ReleaseOfferAsync(Guid organizationId, Guid applicationId, string actorName, ReleaseOfferRequestDto request, CancellationToken cancellationToken);
    Task<HiringWorkflowResult<JobApplicationDto>> RespondToOfferAsync(Guid candidateId, Guid applicationId, string actorName, UpdateOfferStatusRequestDto request, CancellationToken cancellationToken);
}
