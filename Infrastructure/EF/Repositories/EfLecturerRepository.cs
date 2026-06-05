using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF.Repositories;

public class EfLecturerRepository : EfGenericRepository<Lecturer, Guid>, ILecturerRepository
{
    public EfLecturerRepository(UniversityDbContext db) : base(db) { }

    public Task<List<Lecturer>> FindByFacultyAsync(string faculty) =>
        _set.Where(l => l.Faculty == faculty).ToListAsync();

    public Task<List<Lecturer>> FindByTitleAsync(string title) =>
        _set.Where(l => l.Title == title).ToListAsync();
}
