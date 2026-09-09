using ApplicationCore.Interfaces.University;
using Infrastructure.EF.Repositories;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.EF;

public class EfUniversityUnitOfWork : IUniversityUnitOfWork, IDisposable
{
    private readonly UniversityDbContext _db;
    private IDbContextTransaction? _transaction;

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

    /// Jedyne miejsce, w ktorym zmiany trafiaja do bazy. Repozytoria tylko je sledza.
    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();

    public async Task BeginTransactionAsync()
    {
        if (_transaction is not null) return;
        _transaction = await _db.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        if (_transaction is null) return;

        await _transaction.CommitAsync();
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackTransactionAsync()
    {
        if (_transaction is null) return;

        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public void Dispose() => _transaction?.Dispose();
}
