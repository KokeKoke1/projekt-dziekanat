using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.EF.Repositories;

public class EfLecturerRepository : EfGenericRepository<Lecturer>, ILecturerRepository
{
    public EfLecturerRepository(UniversityDbContext db) : base(db) { }

    public async Task<IReadOnlyList<Lecturer>> FindByFacultyAsync(string faculty) =>
        await _set.Where(l => l.Faculty == faculty).ToListAsync();

    public async Task<IReadOnlyList<Lecturer>> FindByTitleAsync(string title) =>
        await _set.Where(l => l.Title == title).ToListAsync();
}
