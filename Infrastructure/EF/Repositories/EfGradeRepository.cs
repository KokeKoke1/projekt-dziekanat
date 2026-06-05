using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF.Repositories;

public class EfGradeRepository : EfGenericRepository<Grade, Guid>, IGradeRepository
{
    public EfGradeRepository(UniversityDbContext db) : base(db) { }

    public Task<List<Grade>> FindByStudentIdAsync(Guid studentId) =>
        _set.Where(g => g.StudentId == studentId).ToListAsync();
}
