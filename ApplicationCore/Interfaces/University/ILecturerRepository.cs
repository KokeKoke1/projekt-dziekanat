using ApplicationCore.Commons.Repository;
using ApplicationCore.Models.University;

namespace ApplicationCore.Interfaces.University;

public interface ILecturerRepository : IGenericRepositoryAsync<Lecturer>
{
    Task<IReadOnlyList<Lecturer>> FindByFacultyAsync(string faculty);
    Task<IReadOnlyList<Lecturer>> FindByTitleAsync(string title);
}
