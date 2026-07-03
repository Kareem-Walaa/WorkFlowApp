using SupabaseClient = global::Supabase.Client;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Supabase;

public class SupabaseIrTypeService : IIrTypeService
{
    private readonly SupabaseClient _client;

    public SupabaseIrTypeService(SupabaseClient client)
    {
        _client = client;
    }

    public async Task<IReadOnlyList<IrType>> GetActiveIrTypesAsync()
    {
        var response = await _client.From<IrType>()
            .Where(t => t.IsActive == true)
            .Order(t => t.Name, Postgrest.Constants.Ordering.Ascending)
            .Get();
        return response.Models;
    }

    public async Task<IReadOnlyList<IrType>> GetAllIrTypesAsync()
    {
        var response = await _client.From<IrType>()
            .Order(t => t.Name, Postgrest.Constants.Ordering.Ascending)
            .Get();
        return response.Models;
    }

    public async Task<IrType> CreateIrTypeAsync(IrType irType)
    {
        var response = await _client.From<IrType>().Insert(irType);
        return response.Models.Single();
    }

    public async Task SetIrTypeActiveAsync(Guid irTypeId, bool isActive)
    {
        await _client.From<IrType>()
            .Where(t => t.Id == irTypeId)
            .Set(t => t.IsActive!, isActive)
            .Update();
    }
}
