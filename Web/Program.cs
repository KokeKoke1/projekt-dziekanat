using ApplicationCore.Commons.Repository;
using ApplicationCore.Interfaces.University;
using ApplicationCore.Models;
using ApplicationCore.Validators;
using BackendLab01;
using BackendLab01.Exceptions;
using FluentValidation;
using FluentValidation.AspNetCore;
using Infrastructure.Memory;
using Infrastructure.Memory.Generators;
using Infrastructure.Memory.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddAutoMapper(typeof(BackendLab01.Mapper.UniversityMappingProfile));

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<StudentCreateDtoValidator>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

builder.Services.AddSingleton<IUniversityUnitOfWork, UniversityUnitOfWork>();
builder.Services.AddSingleton<IStudentService, MemoryStudentService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapRazorPages();
app.MapControllers();

app.MapGet("/api/debug", async (IUniversityUnitOfWork uow) =>
{
    var courses       = await uow.Courses.FindAllAsync();
    var lecturers     = await uow.Lecturers.FindAllAsync();
    var years         = await uow.AcademicYears.FindAllAsync();
    var degreePrograms = await uow.DegreePrograms.FindAllAsync();
    return Results.Ok(new { courses, lecturers, years, degreePrograms });
});

app.Seed();
app.SeedUniversity();
app.Run();
