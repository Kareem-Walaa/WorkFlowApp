using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Mock;

public class MockTemplateService : ITemplateService
{
    private static readonly Guid _cabId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly Guid _trId  = Guid.Parse("20000000-0000-0000-0000-000000000002");

    private static readonly IReadOnlyList<DocumentTemplate> _templates =
    [
        new DocumentTemplate
        {
            Id          = 1,
            Name        = "Standard Cable Laying IR",
            StoragePath = "templates/cable_laying_ir_v3.docx",
            IrTypeId    = _cabId,
            IsActive    = true,
            IsMock      = true,
            CreatedAt   = DateTime.UtcNow.AddMonths(-6),
        },
        new DocumentTemplate
        {
            Id          = 2,
            Name        = "Transformer Inspection Report",
            StoragePath = "templates/transformer_ir_v2.docx",
            IrTypeId    = _trId,
            IsActive    = true,
            IsMock      = true,
            CreatedAt   = DateTime.UtcNow.AddMonths(-3),
        },
    ];

    public Task<IReadOnlyList<DocumentTemplate>> GetAllTemplatesAsync()
        => Task.FromResult(_templates);

    public Task<IReadOnlyList<DocumentTemplate>> GetTemplatesForIrTypeAsync(Guid? irTypeId)
    {
        if (irTypeId is null)
            return Task.FromResult(_templates);

        var filtered = _templates.Where(t => t.IrTypeId == irTypeId).ToList();
        return Task.FromResult<IReadOnlyList<DocumentTemplate>>(filtered);
    }
}
