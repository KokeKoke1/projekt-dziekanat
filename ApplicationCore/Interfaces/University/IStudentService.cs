using ApplicationCore.DTOs.University;

namespace ApplicationCore.Interfaces.University;

public interface IStudentService
{
    Task<PagedResultDto<StudentSummaryDto>> GetPagedAsync(int page, int pageSize);
    Task<StudentDetailDto?> GetByIdAsync(Guid id);
    Task<StudentSummaryDto> AddStudentAsync(StudentCreateDto dto);
    Task<StudentSummaryDto?> UpdateStudentAsync(Guid id, StudentUpdateDto dto);
    Task<bool> DeleteStudentAsync(Guid id);
    Task<GradeSummaryDto> AddGradeAsync(Guid studentId, GradeCreateDto dto);
    Task<GradeSummaryDto?> UpdateGradeAsync(Guid studentId, Guid gradeId, GradeUpdateDto dto);
    Task<List<GradeSummaryDto>> GetGradesAsync(Guid studentId);
}
