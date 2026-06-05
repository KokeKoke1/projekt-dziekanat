using ApplicationCore.Models.University;

namespace ApplicationCore.DTOs.University;

public record GradeSummaryDto(
    Guid Id,
    Guid CourseId,
    string CourseName,
    Guid LecturerId,
    string LecturerName,
    string AcademicYear,
    GradeValue Value,
    GradeType Type,
    DateOnly IssueDate
);

public record GradeCreateDto(
    Guid CourseId,
    Guid LecturerId,
    Guid AcademicYearId,
    GradeValue Value,
    GradeType Type,
    DateOnly IssueDate
);

public record GradeUpdateDto(
    GradeValue Value,
    GradeType Type,
    DateOnly IssueDate
);
