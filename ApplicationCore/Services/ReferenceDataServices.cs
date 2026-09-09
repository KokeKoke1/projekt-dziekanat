using ApplicationCore.DTOs.University;
using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace ApplicationCore.Services;

public class AcademicYearService : IAcademicYearService
{
    private readonly IUniversityUnitOfWork _uow;

    public AcademicYearService(IUniversityUnitOfWork uow) => _uow = uow;

    public async Task<List<AcademicYearDto>> GetAllAsync()
    {
        var years = await _uow.AcademicYears.FindAllAsync();
        return years.OrderBy(y => y.StartYear).Select(ToDto).ToList();
    }

    public async Task<AcademicYearDto?> GetByIdAsync(Guid id)
    {
        var year = await _uow.AcademicYears.FindByIdAsync(id);
        return year is null ? null : ToDto(year);
    }

    public async Task<AcademicYearDto> AddAsync(AcademicYearCreateDto dto)
    {
        var year = new AcademicYear { Name = dto.Name, StartYear = dto.StartYear, EndYear = dto.EndYear };

        await _uow.AcademicYears.AddAsync(year);
        await _uow.SaveChangesAsync();
        return ToDto(year);
    }

    private static AcademicYearDto ToDto(AcademicYear y) => new(y.Id, y.Name, y.StartYear, y.EndYear);
}

public class DegreeProgramService : IDegreeProgramService
{
    private readonly IUniversityUnitOfWork _uow;

    public DegreeProgramService(IUniversityUnitOfWork uow) => _uow = uow;

    public async Task<List<DegreeProgramDto>> GetAllAsync()
    {
        var programs = await _uow.DegreePrograms.FindAllAsync();
        return programs.OrderBy(p => p.Code).Select(ToDto).ToList();
    }

    public async Task<DegreeProgramDto?> GetByIdAsync(Guid id)
    {
        var program = await _uow.DegreePrograms.FindByIdAsync(id);
        return program is null ? null : ToDto(program);
    }

    public async Task<DegreeProgramDto> AddAsync(DegreeProgramCreateDto dto)
    {
        var program = new DegreeProgram { Name = dto.Name, Code = dto.Code };

        await _uow.DegreePrograms.AddAsync(program);
        await _uow.SaveChangesAsync();
        return ToDto(program);
    }

    private static DegreeProgramDto ToDto(DegreeProgram p) => new(p.Id, p.Name, p.Code);
}
