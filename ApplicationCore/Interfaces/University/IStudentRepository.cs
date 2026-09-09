using ApplicationCore.Commons.Repository;
using ApplicationCore.Models.University;

namespace ApplicationCore.Interfaces.University;

public interface IStudentRepository : IGenericRepository<Student, Guid>
{
    Task<List<Student>> FindByYearAsync(int year);
    Task<List<Student>> FindByProgramAsync(string programCode);
    Task<List<Student>> FindByStatusAsync(StudentStatus status);
    Task<(List<Student> Items, int TotalCount)> FindPagedAsync(int page, int pageSize);

    /// Student wraz z ocenami i ich przedmiotami/wykladowcami/latami akademickimi.
    Task<Student?> FindByIdWithGradesAsync(Guid id);
}
