using ApplicationCore.Models.University;

namespace ApplicationCore.DTOs.University;

public record StudentSummaryDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string ProgramCode,
    int YearOfStudy,
    StudentStatus Status
);

public record StudentDetailDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string Pesel,
    string ProgramCode,
    int YearOfStudy,
    StudentStatus Status,
    List<GradeSummaryDto> Grades,
    string? CreatedByUserId = null
);

public record StudentCreateDto(
    string FirstName,
    string LastName,
    string Email,
    string Pesel,
    string ProgramCode,
    int YearOfStudy,
    StudentStatus Status
);

public record StudentUpdateDto(
    string FirstName,
    string LastName,
    string Email,
    string ProgramCode,
    int YearOfStudy,
    StudentStatus Status
);
