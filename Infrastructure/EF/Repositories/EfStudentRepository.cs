using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF.Repositories;

public class EfStudentRepository : EfGenericRepository<Student>, IStudentRepository
{
    public EfStudentRepository(UniversityDbContext db) : base(db) { }

    public async Task<IReadOnlyList<Student>> FindByYearAsync(int year) =>
        await _set.Where(s => s.YearOfStudy == year).ToListAsync();

    public async Task<IReadOnlyList<Student>> FindByProgramAsync(string programCode) =>
        await _set.Where(s => s.ProgramCode == programCode).ToListAsync();

    public async Task<IReadOnlyList<Student>> FindByStatusAsync(StudentStatus status) =>
        await _set.Where(s => s.Status == status).ToListAsync();

    public Task<Student?> FindByIdWithGradesAsync(Guid id) =>
        _set.Include(s => s.Grades).ThenInclude(g => g.Course)
            .Include(s => s.Grades).ThenInclude(g => g.Lecturer)
            .Include(s => s.Grades).ThenInclude(g => g.AcademicYear)
            .FirstOrDefaultAsync(s => s.Id == id);
}
