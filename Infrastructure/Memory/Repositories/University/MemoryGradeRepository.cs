using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.Memory.Repositories.University;

public class MemoryGradeRepository : MemoryGenericRepository<Grade>, IGradeRepository
{
    private readonly ICourseRepository? _courses;
    private readonly ILecturerRepository? _lecturers;
    private readonly IAcademicYearRepository? _years;

    public MemoryGradeRepository() { }

    /// Wariant uzywany przez UnitOfWork - pozwala odtworzyc wlasciwosci nawigacyjne,
    /// ktore w EF wypelnia Include.
    public MemoryGradeRepository(
        ICourseRepository courses,
        ILecturerRepository lecturers,
        IAcademicYearRepository years)
    {
        _courses = courses;
        _lecturers = lecturers;
        _years = years;
    }

    public async Task<IReadOnlyList<Grade>> FindByStudentIdAsync(Guid studentId) =>
        (await FindAllAsync()).Where(g => g.StudentId == studentId).ToList();

    public async Task<IReadOnlyList<Grade>> FindByStudentIdWithDetailsAsync(Guid studentId)
    {
        var grades = await FindByStudentIdAsync(studentId);
        foreach (var grade in grades) await LoadDetailsAsync(grade);
        return grades;
    }

    public async Task<Grade?> FindByIdWithDetailsAsync(Guid id)
    {
        var grade = await FindByIdAsync(id);
        if (grade is not null) await LoadDetailsAsync(grade);
        return grade;
    }

    private async Task LoadDetailsAsync(Grade grade)
    {
        if (_courses is not null)
        {
            var course = await _courses.FindByIdAsync(grade.CourseId);
            if (course is not null) grade.Course = course;
        }

        if (_lecturers is not null)
        {
            var lecturer = await _lecturers.FindByIdAsync(grade.LecturerId);
            if (lecturer is not null) grade.Lecturer = lecturer;
        }

        if (_years is not null)
        {
            var year = await _years.FindByIdAsync(grade.AcademicYearId);
            if (year is not null) grade.AcademicYear = year;
        }
    }
}
