using ApplicationCore.DTOs.University;
using ApplicationCore.Exceptions;
using ApplicationCore.Models.University;

namespace ApplicationCore.Interfaces.University;

public class MemoryStudentService : IStudentService
{
    private readonly IUniversityUnitOfWork _uow;

    public MemoryStudentService(IUniversityUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<PagedResultDto<StudentSummaryDto>> GetPagedAsync(int page, int pageSize)
    {
        var (items, total) = await _uow.Students.FindPagedAsync(page, pageSize);
        var dtos = items.Select(ToSummary).ToList();
        return new PagedResultDto<StudentSummaryDto>(dtos, total, page, pageSize);
    }

    public async Task<StudentDetailDto?> GetByIdAsync(Guid id)
    {
        var student = await _uow.Students.FindByIdAsync(id);
        if (student is null) return null;

        var grades = await BuildGradeSummaries(student.Grades);
        return ToDetail(student, grades);
    }

    public async Task<StudentSummaryDto> AddStudentAsync(StudentCreateDto dto)
    {
        var student = new Student
        {
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            Pesel = dto.Pesel,
            ProgramCode = dto.ProgramCode,
            YearOfStudy = dto.YearOfStudy,
            Status = dto.Status
        };
        _uow.Students.Add(student);
        return ToSummary(student);
    }

    public async Task<StudentSummaryDto?> UpdateStudentAsync(Guid id, StudentUpdateDto dto)
    {
        var student = await _uow.Students.FindByIdAsync(id);
        if (student is null) return null;

        student.FirstName = dto.FirstName;
        student.LastName = dto.LastName;
        student.Email = dto.Email;
        student.ProgramCode = dto.ProgramCode;
        student.YearOfStudy = dto.YearOfStudy;
        student.Status = dto.Status;

        _uow.Students.Update(id, student);
        return ToSummary(student);
    }

    public async Task<bool> DeleteStudentAsync(Guid id)
    {
        var student = await _uow.Students.FindByIdAsync(id);
        if (student is null) return false;

        _uow.Students.RemoveById(id);
        return true;
    }

    public async Task<GradeSummaryDto> AddGradeAsync(Guid studentId, GradeCreateDto dto)
    {
        var student = await _uow.Students.FindByIdAsync(studentId)
            ?? throw new StudentNotFoundException(studentId);

        var course = await _uow.Courses.FindByIdAsync(dto.CourseId)
            ?? throw new CourseNotFoundException(dto.CourseId);

        var lecturer = await _uow.Lecturers.FindByIdAsync(dto.LecturerId)
            ?? throw new LecturerNotFoundException(dto.LecturerId);

        var academicYear = await _uow.AcademicYears.FindByIdAsync(dto.AcademicYearId)
            ?? throw new AcademicYearNotFoundException(dto.AcademicYearId);

        var grade = new Grade
        {
            StudentId = studentId,
            CourseId = dto.CourseId,
            LecturerId = dto.LecturerId,
            AcademicYearId = dto.AcademicYearId,
            Value = dto.Value,
            Type = dto.Type,
            IssueDate = dto.IssueDate
        };

        _uow.Grades.Add(grade);
        student.Grades.Add(grade);
        _uow.Students.Update(studentId, student);

        return new GradeSummaryDto(
            grade.Id,
            course.Id, course.Name,
            lecturer.Id, lecturer.FullName,
            academicYear.ToString(),
            grade.Value, grade.Type, grade.IssueDate
        );
    }

    public async Task<GradeSummaryDto?> UpdateGradeAsync(Guid studentId, Guid gradeId, GradeUpdateDto dto)
    {
        var student = await _uow.Students.FindByIdAsync(studentId)
            ?? throw new StudentNotFoundException(studentId);

        var grade = await _uow.Grades.FindByIdAsync(gradeId);
        if (grade is null || grade.StudentId != studentId) return null;

        grade.Value = dto.Value;
        grade.Type = dto.Type;
        grade.IssueDate = dto.IssueDate;
        _uow.Grades.Update(gradeId, grade);

        var course = await _uow.Courses.FindByIdAsync(grade.CourseId);
        var lecturer = await _uow.Lecturers.FindByIdAsync(grade.LecturerId);
        var year = await _uow.AcademicYears.FindByIdAsync(grade.AcademicYearId);

        return new GradeSummaryDto(
            grade.Id,
            grade.CourseId, course?.Name ?? "",
            grade.LecturerId, lecturer?.FullName ?? "",
            year?.ToString() ?? "",
            grade.Value, grade.Type, grade.IssueDate
        );
    }

    public async Task<List<GradeSummaryDto>> GetGradesAsync(Guid studentId)
    {
        var student = await _uow.Students.FindByIdAsync(studentId)
            ?? throw new StudentNotFoundException(studentId);

        return await BuildGradeSummaries(student.Grades);
    }

    private async Task<List<GradeSummaryDto>> BuildGradeSummaries(List<Grade> grades)
    {
        var result = new List<GradeSummaryDto>();
        foreach (var g in grades)
        {
            var course = await _uow.Courses.FindByIdAsync(g.CourseId);
            var lecturer = await _uow.Lecturers.FindByIdAsync(g.LecturerId);
            var year = await _uow.AcademicYears.FindByIdAsync(g.AcademicYearId);

            result.Add(new GradeSummaryDto(
                g.Id,
                g.CourseId, course?.Name ?? "",
                g.LecturerId, lecturer?.FullName ?? "",
                year?.ToString() ?? "",
                g.Value, g.Type, g.IssueDate
            ));
        }
        return result;
    }

    private static StudentSummaryDto ToSummary(Student s) =>
        new(s.Id, s.FirstName, s.LastName, s.Email, s.ProgramCode, s.YearOfStudy, s.Status);

    private static StudentDetailDto ToDetail(Student s, List<GradeSummaryDto> grades) =>
        new(s.Id, s.FirstName, s.LastName, s.Email, s.Pesel, s.ProgramCode, s.YearOfStudy, s.Status, grades);
}
