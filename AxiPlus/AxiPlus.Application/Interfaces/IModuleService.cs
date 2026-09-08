using AxiPlus.Application.DTOs.Modules;

namespace AxiPlus.Application.Interfaces;

public interface IModuleService
{
    /// <summary>
    /// Retrieves all for IModuleService.
    /// </summary>
    Task<List<ModuleDto>> GetAllAsync();

    /// <summary>
    /// Retrieves by id for IModuleService.
    /// </summary>
    Task<ModuleDto?> GetByIdAsync(int id);

    /// <summary>
    /// Creates data for IModuleService.
    /// </summary>
    Task<ModuleDto> CreateAsync(CreateModuleDto dto);

    /// <summary>
    /// Deletes data for IModuleService.
    /// </summary>
    Task<bool> DeleteAsync(int id);

    /// <summary>
    /// Retrieves student modules for IModuleService.
    /// </summary>
    Task<List<StudentModuleDto>> GetStudentModulesAsync(Guid studentUserId);

    /// <summary>
    /// Retrieves module details for IModuleService.
    /// </summary>
    Task<ModuleDetailsDto> GetModuleDetailsAsync(Guid studentUserId, int moduleId);
}