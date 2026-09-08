using AxiPlus.Application.DTOs.Assignments;

namespace AxiPlus.Application.Interfaces;

public interface IAssignmentService
{
    /// <summary>
    /// Retrieves for student for IAssignmentService.
    /// </summary>
    Task<List<StudentAssignmentDto>> GetForStudentAsync(string email);

    /// <summary>
    /// Submits data for IAssignmentService.
    /// </summary>
    Task<StudentAssignmentDto?> SubmitAsync(
        string email,
        Guid assignmentId,
        SubmitAssignmentDto dto);
}
