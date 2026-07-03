using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Mock;

public class MockVillageService : IVillageService
{
    private static readonly IReadOnlyList<Village> _villages =
    [
        new Village { Id = 1,  Name = "Al-Rawdah" },
        new Village { Id = 2,  Name = "Al-Khobar" },
        new Village { Id = 3,  Name = "Dammam East" },
        new Village { Id = 4,  Name = "Qatif" },
        new Village { Id = 5,  Name = "Al-Ahsa" },
        new Village { Id = 6,  Name = "Al-Hofuf" },
        new Village { Id = 7,  Name = "Jubail" },
        new Village { Id = 8,  Name = "Ras Tanura" },
        new Village { Id = 9,  Name = "Tarut" },
        new Village { Id = 10, Name = "Abu Ali Island" },
    ];

    public Task<IReadOnlyList<Village>> GetAllVillagesAsync()
        => Task.FromResult(_villages);
}
