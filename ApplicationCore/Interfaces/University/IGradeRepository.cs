using ApplicationCore.Commons.Repository;
using ApplicationCore.Models.University;

namespace ApplicationCore.Interfaces.University;

public interface IGradeRepository : IGenericRepository<Grade, Guid>
{
    Task<List<Grade>> FindByStudentIdAsync(Guid studentId);

    /// Oceny studenta z dociagnietym przedmiotem, wykladowca i rokiem akademickim.
    /// Jedno zapytanie zamiast osobnego dla kazdej oceny.
    Task<List<Grade>> FindByStudentIdWithDetailsAsync(Guid studentId);

    Task<Grade?> FindByIdWithDetailsAsync(Guid id);
}
