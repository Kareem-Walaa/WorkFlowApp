using SupabaseClient = global::Supabase.Client;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Supabase;

public class SupabaseProjectService : IProjectService
{
    private readonly SupabaseClient _client;

    public SupabaseProjectService(SupabaseClient client)
    {
        _client = client;
    }

    public async Task<IReadOnlyList<Project>> GetActiveProjectsAsync()
    {
        var response = await _client.From<Project>()
            .Where(p => p.IsActive == true)
            .Order(p => p.Name, Postgrest.Constants.Ordering.Ascending)
            .Get();
        return response.Models;
    }

    public async Task<IReadOnlyList<Project>> GetAllProjectsAsync()
    {
        var response = await _client.From<Project>()
            .Order(p => p.Name, Postgrest.Constants.Ordering.Ascending)
            .Get();
        return response.Models;
    }

    public async Task<Project> CreateProjectAsync(Project project)
    {
        var response = await _client.From<Project>().Insert(project);
        return response.Models.Single();
    }

    public async Task ArchiveProjectAsync(Guid projectId)
    {
        await _client.From<Project>()
            .Where(p => p.Id == projectId)
            .Set(p => p.IsActive!, false)
            .Update();
    }

    public async Task<Project> UpdateProjectAsync(Project project)
    {
        var response = await _client.From<Project>().Update(project);
        return response.Models.Single();
    }
}
