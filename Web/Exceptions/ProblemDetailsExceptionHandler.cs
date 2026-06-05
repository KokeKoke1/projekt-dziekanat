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
            StudentNotFoundException => (StatusCodes.Status404NotFound, "Student nie znaleziony"),
            LecturerNotFoundException => (StatusCodes.Status404NotFound, "Wykładowca nie znaleziony"),
            CourseNotFoundException => (StatusCodes.Status404NotFound, "Przedmiot nie znaleziony"),
            AcademicYearNotFoundException => (StatusCodes.Status404NotFound, "Rok akademicki nie znaleziony"),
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
