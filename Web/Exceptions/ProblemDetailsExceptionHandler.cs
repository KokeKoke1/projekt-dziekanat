using ApplicationCore.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BackendLab01.Exceptions;

public class ProblemDetailsExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;

    public ProblemDetailsExceptionHandler(IProblemDetailsService problemDetailsService)
    {
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            // Zasob wskazany w sciezce URL nie istnieje -> 404
            StudentNotFoundException      => (StatusCodes.Status404NotFound, "Student nie znaleziony"),
            GradeNotFoundException        => (StatusCodes.Status404NotFound, "Ocena nie znaleziona"),

            // Zalogowany, ale nie wlasciciel wpisu i nie admin -> 403
            ForbiddenOperationException   => (StatusCodes.Status403Forbidden, "Brak uprawnień"),

            // Bledne dane logowania / zly lub wygasly refresh token -> 401
            UnauthorizedAccessException   => (StatusCodes.Status401Unauthorized, "Nieautoryzowany"),

            // Identyfikator przekazany w ciele zadania wskazuje na nieistniejacy zasob.
            // Skladnia jest poprawna, tresc nie - stad 422, a nie 400.
            LecturerNotFoundException     => (StatusCodes.Status422UnprocessableEntity, "Wykładowca nie znaleziony"),
            CourseNotFoundException       => (StatusCodes.Status422UnprocessableEntity, "Przedmiot nie znaleziony"),
            AcademicYearNotFoundException => (StatusCodes.Status422UnprocessableEntity, "Rok akademicki nie znaleziony"),

            _ => (StatusCodes.Status500InternalServerError, "Błąd serwera")
        };

        httpContext.Response.StatusCode = statusCode;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Title = title,
                Detail = exception.Message,
                Status = statusCode
            },
            Exception = exception
        });
    }
}
