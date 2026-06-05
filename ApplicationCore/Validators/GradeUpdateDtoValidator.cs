using ApplicationCore.DTOs.University;
using ApplicationCore.Models.University;
using FluentValidation;

namespace ApplicationCore.Validators;

public class GradeUpdateDtoValidator : AbstractValidator<GradeUpdateDto>
{
    private static readonly GradeValue[] ValidValues =
    [
        GradeValue.Grade20, GradeValue.Grade30, GradeValue.Grade35,
        GradeValue.Grade40, GradeValue.Grade45, GradeValue.Grade50
    ];

    public GradeUpdateDtoValidator()
    {
        RuleFor(x => x.Value)
            .Must(v => ValidValues.Contains(v))
            .WithMessage("Nieprawidłowa wartość oceny. Dozwolone: 2.0, 3.0, 3.5, 4.0, 4.5, 5.0.");

        RuleFor(x => x.IssueDate)
            .NotEmpty().WithMessage("Data wystawienia jest wymagana.")
            .LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("Data wystawienia nie może być w przyszłości.");
    }
}
