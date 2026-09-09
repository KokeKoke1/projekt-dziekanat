using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF.Repositories;

public class EfGradeRepository : EfGenericRepository<Grade, Guid>, IGradeRepository
{
    public EfGradeRepository(UniversityDbContext db) : base(db) { }

    public Task<List<Grade>> FindByStudentIdAsync(Guid studentId) =>
        _set.Where(g => g.StudentId == studentId).ToListAsync();

    public Task<List<Grade>> FindByStudentIdWithDetailsAsync(Guid studentId) =>
        WithDetails().Where(g => g.StudentId == studentId).ToListAsync();

    public Task<Grade?> FindByIdWithDetailsAsync(Guid id) =>
        WithDetails().FirstOrDefaultAsync(g => g.Id == id);

    private IQueryable<Grade> WithDetails() =>
        _set.Include(g => g.Course)
            .Include(g => g.Lecturer)
            .Include(g => g.AcademicYear);
}
