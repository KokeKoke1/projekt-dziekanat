using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.EF.Repositories;

public class EfAcademicYearRepository : EfGenericRepository<AcademicYear>, IAcademicYearRepository
{
    public EfAcademicYearRepository(UniversityDbContext db) : base(db) { }
}
