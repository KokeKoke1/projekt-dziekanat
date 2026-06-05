namespace ApplicationCore.DTOs.University;

public record LecturerSummaryDto(
    Guid Id,
    string Title,
    string FullName
);

public record LecturerDetailDto(
    Guid Id,
    string Title,
    string FirstName,
    string LastName,
    string Email,
    string Faculty
);

public record LecturerCreateDto(
    string Title,
    string FirstName,
    string LastName,
    string Email,
    string Pesel,
    string Faculty
);

public record LecturerUpdateDto(
    string Title,
    string FirstName,
    string LastName,
    string Email,
    string Faculty
);
