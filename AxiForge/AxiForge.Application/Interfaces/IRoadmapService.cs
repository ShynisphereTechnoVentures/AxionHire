using AxiForge.Application.DTOs.Roadmaps;

namespace AxiForge.Application.Interfaces;

public interface IRoadmapService
{
    /// <summary>
    /// Retrieves templates for IRoadmapService.
    /// </summary>
    Task<List<RoadmapTemplateDto>> GetTemplatesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves template for IRoadmapService.
    /// </summary>
    Task<RoadmapDetailDto?> GetTemplateAsync(Guid roadmapId, CancellationToken cancellationToken);

    /// <summary>
    /// Performs the enroll operation for IRoadmapService.
    /// </summary>
    Task<StudentRoadmapDto> EnrollAsync(Guid accountId, Guid roadmapId, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves my roadmaps for IRoadmapService.
    /// </summary>
    Task<List<StudentRoadmapDto>> GetMyRoadmapsAsync(Guid accountId, CancellationToken cancellationToken);
}
