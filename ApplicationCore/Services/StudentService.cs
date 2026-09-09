using ApplicationCore.DTOs.University;
using ApplicationCore.Events;
using ApplicationCore.Exceptions;
using ApplicationCore.Interfaces.Messaging;
using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;

namespace ApplicationCore.Services;

public class StudentService : IStudentService
{
    private readonly IUniversityUnitOfWork _uow;
    private readonly IGradeEventPublisher _events;

    public StudentService(IUniversityUnitOfWork uow, IGradeEventPublisher events)
    {
        _uow = uow;
        _events = events;
    }

    public async Task<PagedResultDto<StudentSummaryDto>> GetPagedAsync(int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;

        var paged = await _uow.Students.FindPagedAsync(page, pageSize);
        return new PagedResultDto<StudentSummaryDto>(
            paged.Items.Select(ToSummary).ToList(), paged.TotalCount, paged.Page, paged.PageSize);
    }

    public async Task<StudentDetailDto?> GetByIdAsync(Guid id)
    {
        var student = await _uow.Students.FindByIdWithGradesAsync(id);
        if (student is null) return null;

        var grades = student.Grades.Select(ToGradeSummary).ToList();
        return ToDetail(student, grades);
    }

    public async Task<StudentSummaryDto> AddStudentAsync(StudentCreateDto dto, string? userId = null)
    {
        var student = new Student
        {
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            Pesel = dto.Pesel,
            ProgramCode = dto.ProgramCode,
            YearOfStudy = dto.YearOfStudy,
            Status = dto.Status,
            DegreeProgramId = await ResolveDegreeProgramIdAsync(dto.ProgramCode),
            CreatedByUserId = userId
        };

        await _uow.Students.AddAsync(student);
        await _uow.SaveChangesAsync();
        return ToSummary(student);
    }

    public async Task<StudentSummaryDto?> UpdateStudentAsync(
        Guid id, StudentUpdateDto dto, string? userId = null, bool isAdmin = false)
    {
        var student = await _uow.Students.FindByIdAsync(id);
        if (student is null) return null;

        EnsureCanModify(student.CreatedByUserId, userId, isAdmin, "studenta");

        student.FirstName = dto.FirstName;
        student.LastName = dto.LastName;
        student.Email = dto.Email;
        student.ProgramCode = dto.ProgramCode;
        student.YearOfStudy = dto.YearOfStudy;
        student.Status = dto.Status;
        student.DegreeProgramId = await ResolveDegreeProgramIdAsync(dto.ProgramCode) ?? student.DegreeProgramId;

        await _uow.Students.UpdateAsync(student);
        await _uow.SaveChangesAsync();
        return ToSummary(student);
    }

    public async Task<bool> DeleteStudentAsync(Guid id, string? userId = null, bool isAdmin = false)
    {
        var student = await _uow.Students.FindByIdAsync(id);
        if (student is null) return false;

        EnsureCanModify(student.CreatedByUserId, userId, isAdmin, "studenta");

        await _uow.Students.RemoveByIdAsync(id);
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task<GradeSummaryDto> AddGradeAsync(Guid studentId, GradeCreateDto dto, string? userId = null)
    {
        var student = await _uow.Students.FindByIdAsync(studentId)
            ?? throw new StudentNotFoundException(studentId);
        var course = await _uow.Courses.FindByIdAsync(dto.CourseId)
            ?? throw new CourseNotFoundException(dto.CourseId);
        var lecturer = await _uow.Lecturers.FindByIdAsync(dto.LecturerId)
            ?? throw new LecturerNotFoundException(dto.LecturerId);
        var year = await _uow.AcademicYears.FindByIdAsync(dto.AcademicYearId)
            ?? throw new AcademicYearNotFoundException(dto.AcademicYearId);

        var grade = new Grade
        {
            StudentId = studentId,
            CourseId = dto.CourseId,
            LecturerId = dto.LecturerId,
            AcademicYearId = dto.AcademicYearId,
            Value = dto.Value,
            Type = dto.Type,
            IssueDate = dto.IssueDate,
            CreatedByUserId = userId
        };

        await _uow.Grades.AddAsync(grade);
        await _uow.SaveChangesAsync();

        // Powiadomienie po zatwierdzeniu zapisu - ocena jest juz trwala,
        // wiec ewentualna awaria brokera nie moze jej wycofac.
        await _events.PublishAsync(new GradeIssuedEvent(
            grade.Id, student.Id, student.FullName,
            course.Id, course.Name, lecturer.Id, lecturer.FullName,
            year.ToString(), grade.Value, grade.Type, grade.IssueDate,
            DateTime.UtcNow));

        return new GradeSummaryDto(
            grade.Id, course.Id, course.Name, lecturer.Id, lecturer.FullName,
            year.ToString(), grade.Value, grade.Type, grade.IssueDate);
    }

    public async Task<GradeSummaryDto?> UpdateGradeAsync(
        Guid studentId, Guid gradeId, GradeUpdateDto dto, string? userId = null, bool isAdmin = false)
    {
        _ = await _uow.Students.FindByIdAsync(studentId)
            ?? throw new StudentNotFoundException(studentId);

        var grade = await _uow.Grades.FindByIdAsync(gradeId);
        if (grade is null || grade.StudentId != studentId) return null;

        EnsureCanModify(grade.CreatedByUserId, userId, isAdmin, "tej oceny");

        // Zmieniamy wylacznie wartosc, typ i date - powiazania z przedmiotem,
        // wykladowca i rokiem akademickim sa niezmienne (wymaganie Lab 5).
        grade.Value = dto.Value;
        grade.Type = dto.Type;
        grade.IssueDate = dto.IssueDate;

        await _uow.Grades.UpdateAsync(grade);
        await _uow.SaveChangesAsync();

        var saved = await _uow.Grades.FindByIdWithDetailsAsync(gradeId);
        return saved is null ? null : ToGradeSummary(saved);
    }

    public async Task<List<GradeSummaryDto>> GetGradesAsync(Guid studentId)
    {
        _ = await _uow.Students.FindByIdAsync(studentId)
            ?? throw new StudentNotFoundException(studentId);

        var grades = await _uow.Grades.FindByStudentIdWithDetailsAsync(studentId);
        return grades.Select(ToGradeSummary).ToList();
    }

    private async Task<Guid?> ResolveDegreeProgramIdAsync(string programCode)
    {
        if (string.IsNullOrWhiteSpace(programCode)) return null;

        var programs = await _uow.DegreePrograms.FindAllAsync();
        return programs.FirstOrDefault(p =>
            string.Equals(p.Code, programCode, StringComparison.OrdinalIgnoreCase))?.Id;
    }

    private static void EnsureCanModify(string? ownerId, string? userId, bool isAdmin, string what)
    {
        if (isAdmin) return;
        if (ownerId is not null && ownerId == userId) return;

        throw new ForbiddenOperationException($"Brak uprawnien do modyfikacji {what}.");
    }

    private static StudentSummaryDto ToSummary(Student s) =>
        new(s.Id, s.FirstName, s.LastName, s.Email, s.ProgramCode, s.YearOfStudy, s.Status);

    private static StudentDetailDto ToDetail(Student s, List<GradeSummaryDto> grades) =>
        new(s.Id, s.FirstName, s.LastName, s.Email, s.Pesel, s.ProgramCode,
            s.YearOfStudy, s.Status, grades, s.CreatedByUserId);

    private static GradeSummaryDto ToGradeSummary(Grade g) =>
        new(g.Id,
            g.CourseId, g.Course?.Name ?? string.Empty,
            g.LecturerId, g.Lecturer?.FullName ?? string.Empty,
            g.AcademicYear?.ToString() ?? string.Empty,
            g.Value, g.Type, g.IssueDate);
}
