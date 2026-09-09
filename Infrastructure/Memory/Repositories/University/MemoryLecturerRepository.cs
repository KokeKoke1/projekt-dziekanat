using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.Memory.Repositories.University;

public class MemoryLecturerRepository : MemoryGenericRepository<Lecturer>, ILecturerRepository
{
    public async Task<IReadOnlyList<Lecturer>> FindByFacultyAsync(string faculty) =>
        (await FindAllAsync()).Where(l => l.Faculty == faculty).ToList();

    public async Task<IReadOnlyList<Lecturer>> FindByTitleAsync(string title) =>
        (await FindAllAsync()).Where(l => l.Title == title).ToList();
}
