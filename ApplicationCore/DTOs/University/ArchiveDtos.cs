namespace ApplicationCore.DTOs.University;

public record ArchivedGradeDto(
    Guid GradeId,
    Guid StudentId,
    string StudentName,
    string CourseName,
    string LecturerName,
    string AcademicYear,
    double Value,
    string Type,
    DateOnly IssueDate,
    DateTime ArchivedAt
);

public record CourseStatisticsDto(
    string CourseName,
    int GradeCount,
    double AverageValue,
    double MinValue,
    double MaxValue
);

public record GradeStatisticsDto(
    int TotalGrades,
    double AverageValue,
    List<CourseStatisticsDto> ByCourse
);
