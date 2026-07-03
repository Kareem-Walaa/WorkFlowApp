using SupabaseClient = global::Supabase.Client;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Supabase;

public class SupabaseVillageService : IVillageService
{
    private readonly SupabaseClient _client;

    public SupabaseVillageService(SupabaseClient client)
    {
        _client = client;
    }

    public async Task<IReadOnlyList<Village>> GetAllVillagesAsync()
    {
        var response = await _client.From<Village>()
            .Order(v => v.Name, Postgrest.Constants.Ordering.Ascending)
            .Get();
        return response.Models;
    }
}
