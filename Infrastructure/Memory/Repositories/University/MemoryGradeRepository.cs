using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace Infrastructure.Memory.Repositories.University;

public class MemoryGradeRepository : MemoryGenericRepository<Grade, Guid>, IGradeRepository
{
    public Task<List<Grade>> FindByStudentIdAsync(Guid studentId) =>
        Task.FromResult(FindAll().Where(g => g.StudentId == studentId).ToList());
}
