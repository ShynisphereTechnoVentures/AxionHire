using AxiForge.Application.DTOs.Dashboard;

namespace AxiForge.Application.Interfaces;

public interface IStudentDashboardService
{
    /// <summary>
    /// Retrieves dashboard for IStudentDashboardService.
    /// </summary>
    Task<StudentDashboardDto> GetDashboardAsync(Guid accountId, CancellationToken cancellationToken);
}
