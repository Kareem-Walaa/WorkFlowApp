using SupabaseClient = global::Supabase.Client;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Supabase;

public class SupabaseTemplateService : ITemplateService
{
    private readonly SupabaseClient _client;

    public SupabaseTemplateService(SupabaseClient client)
    {
        _client = client;
    }

    public async Task<IReadOnlyList<DocumentTemplate>> GetAllTemplatesAsync()
    {
        var response = await _client.From<DocumentTemplate>()
            .Where(t => t.IsActive == true)
            .Order(t => t.Name, Postgrest.Constants.Ordering.Ascending)
            .Get();
        return response.Models;
    }

    public async Task<IReadOnlyList<DocumentTemplate>> GetTemplatesForIrTypeAsync(Guid? irTypeId)
    {
        var all = await GetAllTemplatesAsync();
        return irTypeId is null
            ? all
            : all.Where(t => t.IrTypeId is null || t.IrTypeId == irTypeId).ToList();
    }
}
