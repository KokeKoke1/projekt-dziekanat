namespace ApplicationCore.DTOs.University;

// Przedmioty

public record CourseDto(Guid Id, string Name, string Code, int Ects);

public record CourseCreateDto(string Name, string Code, int Ects);

public record CourseUpdateDto(string Name, string Code, int Ects);

// Lata akademickie

public record AcademicYearDto(Guid Id, string Name, int StartYear, int EndYear);

public record AcademicYearCreateDto(string Name, int StartYear, int EndYear);

// Kierunki studiow

public record DegreeProgramDto(Guid Id, string Name, string Code);

public record DegreeProgramCreateDto(string Name, string Code);
