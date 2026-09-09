using ApplicationCore.Commons.Repository;
using ApplicationCore.Models.University;

namespace ApplicationCore.Interfaces.University;

public interface IStudentRepository : IGenericRepositoryAsync<Student>
{
    Task<IReadOnlyList<Student>> FindByYearAsync(int year);
    Task<IReadOnlyList<Student>> FindByProgramAsync(string programCode);
    Task<IReadOnlyList<Student>> FindByStatusAsync(StudentStatus status);

    /// Student wraz z ocenami i ich przedmiotami/wykladowcami/latami akademickimi.
    Task<Student?> FindByIdWithGradesAsync(Guid id);
}
