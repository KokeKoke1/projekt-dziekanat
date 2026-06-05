using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.Memory.Repositories.University;

public class MemoryAcademicYearRepository : MemoryGenericRepository<AcademicYear, Guid>, IAcademicYearRepository
{
}
