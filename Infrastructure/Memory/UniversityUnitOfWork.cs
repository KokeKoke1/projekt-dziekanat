using ApplicationCore.Interfaces.University;
using Infrastructure.Memory.Repositories.University;

namespace Infrastructure.Memory;

public class UniversityUnitOfWork : IUniversityUnitOfWork
{
    public IStudentRepository Students { get; } = new MemoryStudentRepository();
    public ILecturerRepository Lecturers { get; } = new MemoryLecturerRepository();
    public IGradeRepository Grades { get; } = new MemoryGradeRepository();
    public ICourseRepository Courses { get; } = new MemoryCourseRepository();
    public IAcademicYearRepository AcademicYears { get; } = new MemoryAcademicYearRepository();
    public IDegreeProgramRepository DegreePrograms { get; } = new MemoryDegreeProgramRepository();

    public Task<int> SaveChangesAsync() => Task.FromResult(0);
    public Task BeginTransactionAsync() => Task.CompletedTask;
    public Task CommitTransactionAsync() => Task.CompletedTask;
    public Task RollbackTransactionAsync() => Task.CompletedTask;
}
