using ApplicationCore.Commons.Repository;
using ApplicationCore.Models.University;

namespace ApplicationCore.Interfaces.University;

public interface IGradeRepository : IGenericRepository<Grade, Guid>
{
    Task<List<Grade>> FindByStudentIdAsync(Guid studentId);
}
