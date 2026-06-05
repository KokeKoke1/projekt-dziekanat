using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.Memory.Repositories.University;

public class MemoryDegreeProgramRepository : MemoryGenericRepository<DegreeProgram, Guid>, IDegreeProgramRepository
{
}
