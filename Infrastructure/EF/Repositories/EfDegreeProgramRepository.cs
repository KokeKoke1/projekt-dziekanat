using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.EF.Repositories;

public class EfDegreeProgramRepository : EfGenericRepository<DegreeProgram, Guid>, IDegreeProgramRepository
{
    public EfDegreeProgramRepository(UniversityDbContext db) : base(db) { }
}
