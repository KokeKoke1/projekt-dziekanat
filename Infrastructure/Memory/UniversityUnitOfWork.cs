using ApplicationCore.Interfaces.University;
using Infrastructure.Memory.Repositories.University;

namespace Infrastructure.Memory;

public class UniversityUnitOfWork : IUniversityUnitOfWork
{
    public UniversityUnitOfWork()
    {
        Lecturers = new MemoryLecturerRepository();
        Courses = new MemoryCourseRepository();
        AcademicYears = new MemoryAcademicYearRepository();
        DegreePrograms = new MemoryDegreeProgramRepository();
        Grades = new MemoryGradeRepository(Courses, Lecturers, AcademicYears);
        Students = new MemoryStudentRepository(Grades);
    }

    public IStudentRepository Students { get; }
    public ILecturerRepository Lecturers { get; }
    public IGradeRepository Grades { get; }
    public ICourseRepository Courses { get; }
    public IAcademicYearRepository AcademicYears { get; }
    public IDegreeProgramRepository DegreePrograms { get; }

    public Task<int> SaveChangesAsync() => Task.FromResult(0);
    public Task BeginTransactionAsync() => Task.CompletedTask;
    public Task CommitTransactionAsync() => Task.CompletedTask;
    public Task RollbackTransactionAsync() => Task.CompletedTask;
}
