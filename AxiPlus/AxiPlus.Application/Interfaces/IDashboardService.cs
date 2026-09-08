using AxiPlus.Application.DTOs.Dashboard;

namespace AxiPlus.Application.Interfaces;

public interface IDashboardService
{
    /// <summary>
    /// Retrieves student dashboard for IDashboardService.
    /// </summary>
    Task<StudentDashboardDto> GetStudentDashboardAsync(Guid studentId);
}