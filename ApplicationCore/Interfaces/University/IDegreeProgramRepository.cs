using ApplicationCore.Commons.Repository;
using ApplicationCore.Models.University;

namespace ApplicationCore.Interfaces.University;

public interface IDegreeProgramRepository : IGenericRepository<DegreeProgram, Guid>
{
}
