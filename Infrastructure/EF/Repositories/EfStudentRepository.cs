using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF.Repositories;

public class EfStudentRepository : EfGenericRepository<Student, Guid>, IStudentRepository
{
    public EfStudentRepository(UniversityDbContext db) : base(db) { }

    public Task<List<Student>> FindByYearAsync(int year) =>
        _set.Where(s => s.YearOfStudy == year).ToListAsync();

    public Task<List<Student>> FindByProgramAsync(string programCode) =>
        _set.Where(s => s.ProgramCode == programCode).ToListAsync();

    public Task<List<Student>> FindByStatusAsync(StudentStatus status) =>
        _set.Where(s => s.Status == status).ToListAsync();

    public Task<Student?> FindByIdWithGradesAsync(Guid id) =>
        _set.Include(s => s.Grades).ThenInclude(g => g.Course)
            .Include(s => s.Grades).ThenInclude(g => g.Lecturer)
            .Include(s => s.Grades).ThenInclude(g => g.AcademicYear)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<(List<Student> Items, int TotalCount)> FindPagedAsync(int page, int pageSize)
    {
        var total = await _set.CountAsync();
        var items = await _set.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }
}
