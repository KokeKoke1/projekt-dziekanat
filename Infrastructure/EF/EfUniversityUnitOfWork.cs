using ApplicationCore.Interfaces.University;
using Infrastructure.EF.Repositories;

namespace Infrastructure.EF;

public class EfUniversityUnitOfWork : IUniversityUnitOfWork
{
    private readonly UniversityDbContext _db;

    public EfUniversityUnitOfWork(UniversityDbContext db)
    {
        _db = db;
        Students       = new EfStudentRepository(db);
        Lecturers      = new EfLecturerRepository(db);
        Grades         = new EfGradeRepository(db);
        Courses        = new EfCourseRepository(db);
        AcademicYears  = new EfAcademicYearRepository(db);
        DegreePrograms = new EfDegreeProgramRepository(db);
    }

    public IStudentRepository Students { get; }
    public ILecturerRepository Lecturers { get; }
    public IGradeRepository Grades { get; }
    public ICourseRepository Courses { get; }
    public IAcademicYearRepository AcademicYears { get; }
    public IDegreeProgramRepository DegreePrograms { get; }

    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();
    public Task BeginTransactionAsync() => _db.Database.BeginTransactionAsync().ContinueWith(_ => { });
    public Task CommitTransactionAsync() => _db.Database.CommitTransactionAsync();
    public Task RollbackTransactionAsync() => _db.Database.RollbackTransactionAsync();
}
