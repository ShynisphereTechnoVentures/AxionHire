using AxiPlus.Application.DTOs.Attendance;

namespace AxiPlus.Application.Interfaces;

public interface IAttendanceService
{
    /// <summary>
    /// Retrieves for student for IAttendanceService.
    /// </summary>
    Task<StudentAttendanceSummaryDto?> GetForStudentAsync(string email);
}
