namespace ApplicationCore.Interfaces.University;

public interface IUniversityUnitOfWork
{
    IStudentRepository Students { get; }
    ILecturerRepository Lecturers { get; }
    IGradeRepository Grades { get; }
    ICourseRepository Courses { get; }
    IAcademicYearRepository AcademicYears { get; }
    IDegreeProgramRepository DegreePrograms { get; }

    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}
