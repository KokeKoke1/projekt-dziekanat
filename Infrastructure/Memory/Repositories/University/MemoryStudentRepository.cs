using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.Memory.Repositories.University;

public class MemoryStudentRepository : MemoryGenericRepository<Student>, IStudentRepository
{
    private readonly IGradeRepository? _grades;

    public MemoryStudentRepository() { }

    public MemoryStudentRepository(IGradeRepository grades) => _grades = grades;

    public async Task<IReadOnlyList<Student>> FindByYearAsync(int year) =>
        (await FindAllAsync()).Where(s => s.YearOfStudy == year).ToList();

    public async Task<IReadOnlyList<Student>> FindByProgramAsync(string programCode) =>
        (await FindAllAsync()).Where(s => s.ProgramCode == programCode).ToList();

    public async Task<IReadOnlyList<Student>> FindByStatusAsync(StudentStatus status) =>
        (await FindAllAsync()).Where(s => s.Status == status).ToList();

    public async Task<Student?> FindByIdWithGradesAsync(Guid id)
    {
        var student = await FindByIdAsync(id);
        if (student is null) return null;

        if (_grades is not null)
            student.Grades = (await _grades.FindByStudentIdWithDetailsAsync(id)).ToList();

        return student;
    }
}
