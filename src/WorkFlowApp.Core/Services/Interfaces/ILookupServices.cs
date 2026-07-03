using WorkFlowApp.Core.Models;

namespace WorkFlowApp.Core.Services.Interfaces;

public interface IProjectService
{
    Task<IReadOnlyList<Project>> GetActiveProjectsAsync();
    Task<IReadOnlyList<Project>> GetAllProjectsAsync();
    Task<Project> CreateProjectAsync(Project project);
    Task ArchiveProjectAsync(Guid projectId);
    Task<Project> UpdateProjectAsync(Project project);
}

public interface IIrTypeService
{
    Task<IReadOnlyList<IrType>> GetActiveIrTypesAsync();
    Task<IReadOnlyList<IrType>> GetAllIrTypesAsync();
    Task<IrType> CreateIrTypeAsync(IrType irType);
    Task SetIrTypeActiveAsync(Guid irTypeId, bool isActive);
}

public interface IVillageService
{
    Task<IReadOnlyList<Village>> GetAllVillagesAsync();
}

public interface ITemplateService
{
    Task<IReadOnlyList<DocumentTemplate>> GetAllTemplatesAsync();
    Task<IReadOnlyList<DocumentTemplate>> GetTemplatesForIrTypeAsync(Guid? irTypeId);
}
