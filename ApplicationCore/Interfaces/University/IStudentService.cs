using ApplicationCore.DTOs.University;

namespace ApplicationCore.Interfaces.University;

public interface IStudentService
{
    Task<PagedResultDto<StudentSummaryDto>> GetPagedAsync(int page, int pageSize);
    Task<StudentDetailDto?> GetByIdAsync(Guid id);
    Task<StudentSummaryDto> AddStudentAsync(StudentCreateDto dto, string? userId = null);

    /// Rzuca ForbiddenOperationException, gdy userId nie jest tworca wpisu i nie jest adminem.
    Task<StudentSummaryDto?> UpdateStudentAsync(Guid id, StudentUpdateDto dto, string? userId = null, bool isAdmin = false);

    Task<bool> DeleteStudentAsync(Guid id, string? userId = null, bool isAdmin = false);

    Task<GradeSummaryDto> AddGradeAsync(Guid studentId, GradeCreateDto dto, string? userId = null);
    Task<GradeSummaryDto?> UpdateGradeAsync(Guid studentId, Guid gradeId, GradeUpdateDto dto, string? userId = null, bool isAdmin = false);
    Task<List<GradeSummaryDto>> GetGradesAsync(Guid studentId);
}
