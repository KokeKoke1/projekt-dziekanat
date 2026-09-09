using ApplicationCore.Commons.Repository;
using ApplicationCore.Models.University;

namespace ApplicationCore.Interfaces.University;

public interface IGradeRepository : IGenericRepositoryAsync<Grade>
{
    Task<IReadOnlyList<Grade>> FindByStudentIdAsync(Guid studentId);

    /// Oceny studenta z dociagnietym przedmiotem, wykladowca i rokiem akademickim.
    /// Jedno zapytanie zamiast osobnego dla kazdej oceny.
    Task<IReadOnlyList<Grade>> FindByStudentIdWithDetailsAsync(Guid studentId);

    Task<Grade?> FindByIdWithDetailsAsync(Guid id);
}
