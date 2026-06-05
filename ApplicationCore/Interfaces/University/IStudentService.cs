using ApplicationCore.DTOs.University;

namespace ApplicationCore.Interfaces.University;

public interface IStudentService
{
    Task<PagedResultDto<StudentSummaryDto>> GetPagedAsync(int page, int pageSize);
    Task<StudentDetailDto?> GetByIdAsync(Guid id);
    Task<StudentSummaryDto> AddStudentAsync(StudentCreateDto dto, string? userId = null);
    Task<StudentSummaryDto?> UpdateStudentAsync(Guid id, StudentUpdateDto dto);
    Task<bool> DeleteStudentAsync(Guid id);
    Task<GradeSummaryDto> AddGradeAsync(Guid studentId, GradeCreateDto dto, string? userId = null);
    Task<GradeSummaryDto?> UpdateGradeAsync(Guid studentId, Guid gradeId, GradeUpdateDto dto, string? userId = null, bool isAdmin = false);
    Task<List<GradeSummaryDto>> GetGradesAsync(Guid studentId);
}
