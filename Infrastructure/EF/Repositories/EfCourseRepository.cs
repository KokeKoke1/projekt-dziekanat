using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.EF.Repositories;

public class EfCourseRepository : EfGenericRepository<Course, Guid>, ICourseRepository
{
    public EfCourseRepository(UniversityDbContext db) : base(db) { }
}
