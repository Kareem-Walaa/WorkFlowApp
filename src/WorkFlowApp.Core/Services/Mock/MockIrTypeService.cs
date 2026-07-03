using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Mock;

public class MockIrTypeService : IIrTypeService
{
    private readonly List<IrType> _types =
    [
        new IrType
        {
            Id       = Guid.Parse("20000000-0000-0000-0000-000000000001"),
            Name     = "Cable Laying",
            Prefix   = "CAB",
            IsActive = true,
        },
        new IrType
        {
            Id       = Guid.Parse("20000000-0000-0000-0000-000000000002"),
            Name     = "Transformer",
            Prefix   = "TR",
            IsActive = true,
        },
        new IrType
        {
            Id       = Guid.Parse("20000000-0000-0000-0000-000000000003"),
            Name     = "Joint",
            Prefix   = "JNT",
            IsActive = true,
        },
        new IrType
        {
            Id       = Guid.Parse("20000000-0000-0000-0000-000000000004"),
            Name     = "Civil Works",
            Prefix   = "CIV",
            IsActive = true,
        },
    ];

    public Task<IReadOnlyList<IrType>> GetActiveIrTypesAsync()
        => Task.FromResult<IReadOnlyList<IrType>>(_types.Where(t => t.IsActive).ToList());

    public Task<IReadOnlyList<IrType>> GetAllIrTypesAsync()
        => Task.FromResult<IReadOnlyList<IrType>>(_types.ToList());

    public Task<IrType> CreateIrTypeAsync(IrType irType)
    {
        irType.Id = Guid.NewGuid();
        _types.Add(irType);
        return Task.FromResult(irType);
    }

    public Task SetIrTypeActiveAsync(Guid irTypeId, bool isActive)
    {
        var t = _types.FirstOrDefault(x => x.Id == irTypeId);
        if (t is not null) t.IsActive = isActive;
        return Task.CompletedTask;
    }
}
