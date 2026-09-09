using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.EF.Repositories;

public class EfCourseRepository : EfGenericRepository<Course>, ICourseRepository
{
    public EfCourseRepository(UniversityDbContext db) : base(db) { }
}
