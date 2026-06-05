namespace ApplicationCore.DTOs.University;

public abstract record PersonDto(
    string FirstName,
    string LastName,
    string Email
);

public abstract record PersonCreateDto(
    string FirstName,
    string LastName,
    string NationalId,
    string Email
);
