using ApplicationCore.Commons.Repository;
using ApplicationCore.Models.University;

namespace ApplicationCore.Interfaces.University;

public interface ILecturerRepository : IGenericRepository<Lecturer, Guid>
{
    Task<List<Lecturer>> FindByFacultyAsync(string faculty);
    Task<List<Lecturer>> FindByTitleAsync(string title);
}
