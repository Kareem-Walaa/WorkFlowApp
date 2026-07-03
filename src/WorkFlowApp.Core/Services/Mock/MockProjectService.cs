using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Mock;

public class MockProjectService : IProjectService
{
    private readonly List<Project> _projects =
    [
        new Project
        {
            Id        = Guid.Parse("10000000-0000-0000-0000-000000000001"),
            Name      = "Northern Grid",
            Location  = "Dammam to Al-Rawdah",
            Client    = "SEC",
            IsActive  = true,
            CreatedAt = DateTime.UtcNow.AddMonths(-12),
        },
        new Project
        {
            Id        = Guid.Parse("10000000-0000-0000-0000-000000000002"),
            Name      = "Eastern Ring",
            Location  = "Eastern Province",
            Client    = "SEC",
            IsActive  = true,
            CreatedAt = DateTime.UtcNow.AddMonths(-8),
        },
        new Project
        {
            Id        = Guid.Parse("10000000-0000-0000-0000-000000000003"),
            Name      = "Southern Link",
            Location  = "Al-Ahsa Industrial Zone",
            Client    = "SABIC",
            IsActive  = true,
            CreatedAt = DateTime.UtcNow.AddMonths(-4),
        },
    ];

    public Task<IReadOnlyList<Project>> GetActiveProjectsAsync()
        => Task.FromResult<IReadOnlyList<Project>>(_projects.Where(p => p.IsActive).ToList());

    public Task<IReadOnlyList<Project>> GetAllProjectsAsync()
        => Task.FromResult<IReadOnlyList<Project>>(_projects.ToList());

    public Task<Project> CreateProjectAsync(Project project)
    {
        project.Id        = Guid.NewGuid();
        project.CreatedAt = DateTime.UtcNow;
        project.IsActive  = true;
        _projects.Add(project);
        return Task.FromResult(project);
    }

    public Task ArchiveProjectAsync(Guid projectId)
    {
        var p = _projects.FirstOrDefault(x => x.Id == projectId);
        if (p is not null) p.IsActive = false;
        return Task.CompletedTask;
    }

    public Task<Project> UpdateProjectAsync(Project project)
    {
        var idx = _projects.FindIndex(x => x.Id == project.Id);
        if (idx >= 0) _projects[idx] = project;
        return Task.FromResult(project);
    }
}
