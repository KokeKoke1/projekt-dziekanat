using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.Memory.Repositories.University;

public class MemoryStudentRepository : MemoryGenericRepository<Student, Guid>, IStudentRepository
{
    private readonly IGradeRepository? _grades;

    public MemoryStudentRepository() { }

    public MemoryStudentRepository(IGradeRepository grades) => _grades = grades;

    public Task<List<Student>> FindByYearAsync(int year) =>
        Task.FromResult(FindAll().Where(s => s.YearOfStudy == year).ToList());

    public Task<List<Student>> FindByProgramAsync(string programCode) =>
        Task.FromResult(FindAll().Where(s => s.ProgramCode == programCode).ToList());

    public Task<List<Student>> FindByStatusAsync(StudentStatus status) =>
        Task.FromResult(FindAll().Where(s => s.Status == status).ToList());

    public Task<(List<Student> Items, int TotalCount)> FindPagedAsync(int page, int pageSize)
    {
        var all = FindAll();
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult((items, all.Count));
    }

    public async Task<Student?> FindByIdWithGradesAsync(Guid id)
    {
        var student = await FindByIdAsync(id);
        if (student is null) return null;

        if (_grades is not null)
            student.Grades = await _grades.FindByStudentIdWithDetailsAsync(id);

        return student;
    }
}
