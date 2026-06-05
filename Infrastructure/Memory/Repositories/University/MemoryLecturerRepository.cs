using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.Memory.Repositories.University;

public class MemoryLecturerRepository : MemoryGenericRepository<Lecturer, Guid>, ILecturerRepository
{
    public Task<List<Lecturer>> FindByFacultyAsync(string faculty) =>
        Task.FromResult(FindAll().Where(l => l.Faculty == faculty).ToList());

    public Task<List<Lecturer>> FindByTitleAsync(string title) =>
        Task.FromResult(FindAll().Where(l => l.Title == title).ToList());
}
