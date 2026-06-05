using ApplicationCore.DTOs.University;
using FluentValidation;

namespace ApplicationCore.Validators;

public class StudentCreateDtoValidator : AbstractValidator<StudentCreateDto>
{
    public StudentCreateDtoValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Imię jest wymagane.")
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Nazwisko jest wymagane.")
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email jest wymagany.")
            .EmailAddress().WithMessage("Nieprawidłowy format email.");

        RuleFor(x => x.Pesel)
            .NotEmpty().WithMessage("PESEL jest wymagany.")
            .Length(11).WithMessage("PESEL musi mieć dokładnie 11 cyfr.")
            .Matches(@"^\d{11}$").WithMessage("PESEL może zawierać tylko cyfry.");

        RuleFor(x => x.ProgramCode)
            .NotEmpty().WithMessage("Kod kierunku jest wymagany.");

        RuleFor(x => x.YearOfStudy)
            .InclusiveBetween(1, 5).WithMessage("Rok studiów musi być między 1 a 5.");
    }
}
