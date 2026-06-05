using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.EF.Repositories;

public class EfAcademicYearRepository : EfGenericRepository<AcademicYear, Guid>, IAcademicYearRepository
{
    public EfAcademicYearRepository(UniversityDbContext db) : base(db) { }
}
