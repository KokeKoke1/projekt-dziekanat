using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF.Repositories;

public class EfGradeRepository : EfGenericRepository<Grade>, IGradeRepository
{
    public EfGradeRepository(UniversityDbContext db) : base(db) { }

    public async Task<IReadOnlyList<Grade>> FindByStudentIdAsync(Guid studentId) =>
        await _set.Where(g => g.StudentId == studentId).ToListAsync();

    public async Task<IReadOnlyList<Grade>> FindByStudentIdWithDetailsAsync(Guid studentId) =>
        await WithDetails().Where(g => g.StudentId == studentId).ToListAsync();

    public Task<Grade?> FindByIdWithDetailsAsync(Guid id) =>
        WithDetails().FirstOrDefaultAsync(g => g.Id == id);

    private IQueryable<Grade> WithDetails() =>
        _set.Include(g => g.Course)
            .Include(g => g.Lecturer)
            .Include(g => g.AcademicYear);
}
