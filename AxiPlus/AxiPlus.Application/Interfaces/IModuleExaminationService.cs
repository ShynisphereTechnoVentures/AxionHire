using AxiPlus.Application.DTOs.Examinations;

namespace AxiPlus.Application.Interfaces;

public interface IModuleExaminationService
{
    /// <summary>
    /// Retrieves for student for IModuleExaminationService.
    /// </summary>
    Task<ModuleExaminationDto?> GetForStudentAsync(Guid userId, int moduleId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Submits data for IModuleExaminationService.
    /// </summary>
    Task<ModuleExaminationResultDto?> SubmitAsync(Guid userId, int moduleId, SubmitModuleExaminationDto request, CancellationToken cancellationToken = default);
    /// <summary>
    /// Saves data for IModuleExaminationService.
    /// </summary>
    Task<ModuleExaminationDto> SaveAsync(SaveModuleExaminationDto request, CancellationToken cancellationToken = default);
}
