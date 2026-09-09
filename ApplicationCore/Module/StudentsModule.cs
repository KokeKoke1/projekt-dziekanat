using ApplicationCore.Validators;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.Extensions.DependencyInjection;

namespace ApplicationCore.Module;

/// Modul warstwy aplikacji: walidacja danych wejsciowych (Lab 4).
public static class StudentsModule
{
    public static IServiceCollection AddStudentsModule(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<StudentCreateDtoValidator>();
        services.AddFluentValidationAutoValidation();

        return services;
    }
}
