using ApplicationCore.DTOs.University;

namespace ApplicationCore.Interfaces.University;

public interface ILecturerService
{
    Task<List<LecturerSummaryDto>> GetAllAsync();
    Task<LecturerDetailDto?> GetByIdAsync(Guid id);
    Task<LecturerDetailDto> AddAsync(LecturerCreateDto dto);
    Task<LecturerDetailDto?> UpdateAsync(Guid id, LecturerUpdateDto dto);
    Task<bool> DeleteAsync(Guid id);
}

public interface ICourseService
{
    Task<List<CourseDto>> GetAllAsync();
    Task<CourseDto?> GetByIdAsync(Guid id);
    Task<CourseDto> AddAsync(CourseCreateDto dto);
    Task<CourseDto?> UpdateAsync(Guid id, CourseUpdateDto dto);
    Task<bool> DeleteAsync(Guid id);
}

public interface IAcademicYearService
{
    Task<List<AcademicYearDto>> GetAllAsync();
    Task<AcademicYearDto?> GetByIdAsync(Guid id);
    Task<AcademicYearDto> AddAsync(AcademicYearCreateDto dto);
}

public interface IDegreeProgramService
{
    Task<List<DegreeProgramDto>> GetAllAsync();
    Task<DegreeProgramDto?> GetByIdAsync(Guid id);
    Task<DegreeProgramDto> AddAsync(DegreeProgramCreateDto dto);
}
