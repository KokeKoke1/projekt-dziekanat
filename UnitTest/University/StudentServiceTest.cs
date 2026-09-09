using ApplicationCore.DTOs.University;
using ApplicationCore.Exceptions;
using ApplicationCore.Interfaces.Messaging;
using ApplicationCore.Interfaces.University;
using ApplicationCore.Models.University;
using ApplicationCore.Services;
using Infrastructure.Memory;
using Xunit;

namespace UnitTest.University;

/// Testy jednostkowe logiki serwisu studentow na repozytoriach w pamieci.
///
/// Ta sama klasa StudentService dziala na EF i na pamieci - to jest sens
/// wspolnego kontraktu repozytoriow. Tutaj testujemy ja bez bazy i bez HTTP.
public class StudentServiceTest
{
    private readonly IUniversityUnitOfWork _uow = new UniversityUnitOfWork();
    private readonly IStudentService _service;

    public StudentServiceTest()
    {
        _service = new StudentService(_uow, new NullGradeEventPublisher());
    }

    private static StudentCreateDto NewStudentDto(string firstName = "Jan") =>
        new(firstName, "Testowy", $"{firstName.ToLowerInvariant()}@student.pl",
            "03010112345", "INF", 2, StudentStatus.Active);

    private async Task<(Guid CourseId, Guid LecturerId, Guid YearId)> SeedDictionariesAsync()
    {
        var course = await _uow.Courses.AddAsync(new Course { Name = "Bazy danych", Code = "INF201", Ects = 5 });
        var lecturer = await _uow.Lecturers.AddAsync(new Lecturer
        {
            FirstName = "Anna", LastName = "Nowak", Title = "dr", Faculty = "Informatyki"
        });
        var year = await _uow.AcademicYears.AddAsync(new AcademicYear
        {
            Name = "2024/2025", StartYear = 2024, EndYear = 2025
        });

        return (course.Id, lecturer.Id, year.Id);
    }

    [Fact]
    public async Task AddStudentAsync_StoresStudentAndRemembersCreator()
    {
        var created = await _service.AddStudentAsync(NewStudentDto(), userId: "user-1");

        var detail = await _service.GetByIdAsync(created.Id);

        Assert.NotNull(detail);
        Assert.Equal("Jan", detail.FirstName);
        Assert.Equal("user-1", detail.CreatedByUserId);
    }

    [Fact]
    public async Task AddStudentAsync_LinksDegreeProgramByCode()
    {
        await _uow.DegreePrograms.AddAsync(new DegreeProgram { Name = "Informatyka", Code = "INF" });

        var created = await _service.AddStudentAsync(NewStudentDto());
        var student = await _uow.Students.FindByIdAsync(created.Id);

        Assert.NotNull(student!.DegreeProgramId);
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsRequestedPage()
    {
        for (var i = 1; i <= 5; i++)
            await _service.AddStudentAsync(NewStudentDto($"Student{i}"));

        var page = await _service.GetPagedAsync(page: 2, pageSize: 2);

        Assert.Equal(2, page.Items.Count);
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
    }

    [Fact]
    public async Task UpdateStudentAsync_ByCreator_ChangesData()
    {
        var created = await _service.AddStudentAsync(NewStudentDto(), userId: "owner");

        var updated = await _service.UpdateStudentAsync(created.Id,
            new StudentUpdateDto("Jan", "Zmieniony", "j.zmieniony@student.pl", "INF", 3, StudentStatus.Active),
            userId: "owner");

        Assert.Equal("Zmieniony", updated!.LastName);
        Assert.Equal(3, updated.YearOfStudy);
    }

    [Fact]
    public async Task UpdateStudentAsync_ByStranger_Throws()
    {
        var created = await _service.AddStudentAsync(NewStudentDto(), userId: "owner");

        await Assert.ThrowsAsync<ForbiddenOperationException>(() =>
            _service.UpdateStudentAsync(created.Id,
                new StudentUpdateDto("X", "Y", "x@y.pl", "INF", 1, StudentStatus.Active),
                userId: "intruder"));
    }

    [Fact]
    public async Task UpdateStudentAsync_ByAdmin_IsAllowedEvenIfNotCreator()
    {
        var created = await _service.AddStudentAsync(NewStudentDto(), userId: "owner");

        var updated = await _service.UpdateStudentAsync(created.Id,
            new StudentUpdateDto("Jan", "PrzezAdmina", "a@b.pl", "INF", 1, StudentStatus.Active),
            userId: "admin", isAdmin: true);

        Assert.Equal("PrzezAdmina", updated!.LastName);
    }

    [Fact]
    public async Task DeleteStudentAsync_UnknownId_ReturnsFalse()
    {
        Assert.False(await _service.DeleteStudentAsync(Guid.NewGuid(), isAdmin: true));
    }

    [Fact]
    public async Task AddGradeAsync_ThenGetGrades_ReturnsGradeWithNames()
    {
        var ids = await SeedDictionariesAsync();
        var student = await _service.AddStudentAsync(NewStudentDto(), userId: "owner");

        await _service.AddGradeAsync(student.Id,
            new GradeCreateDto(ids.CourseId, ids.LecturerId, ids.YearId,
                GradeValue.Grade45, GradeType.Exam, new DateOnly(2025, 6, 1)),
            userId: "owner");

        var grades = await _service.GetGradesAsync(student.Id);

        var grade = Assert.Single(grades);
        Assert.Equal(GradeValue.Grade45, grade.Value);
        Assert.Equal("Bazy danych", grade.CourseName);
        Assert.Equal("Anna Nowak", grade.LecturerName);
    }

    [Fact]
    public async Task AddGradeAsync_UnknownStudent_Throws()
    {
        var ids = await SeedDictionariesAsync();

        await Assert.ThrowsAsync<StudentNotFoundException>(() =>
            _service.AddGradeAsync(Guid.NewGuid(),
                new GradeCreateDto(ids.CourseId, ids.LecturerId, ids.YearId,
                    GradeValue.Grade40, GradeType.Exam, new DateOnly(2025, 6, 1))));
    }

    [Fact]
    public async Task AddGradeAsync_UnknownCourse_Throws()
    {
        var ids = await SeedDictionariesAsync();
        var student = await _service.AddStudentAsync(NewStudentDto());

        await Assert.ThrowsAsync<CourseNotFoundException>(() =>
            _service.AddGradeAsync(student.Id,
                new GradeCreateDto(Guid.NewGuid(), ids.LecturerId, ids.YearId,
                    GradeValue.Grade40, GradeType.Exam, new DateOnly(2025, 6, 1))));
    }

    [Fact]
    public async Task UpdateGradeAsync_KeepsCourseAndLecturerUnchanged()
    {
        var ids = await SeedDictionariesAsync();
        var student = await _service.AddStudentAsync(NewStudentDto(), userId: "owner");

        var created = await _service.AddGradeAsync(student.Id,
            new GradeCreateDto(ids.CourseId, ids.LecturerId, ids.YearId,
                GradeValue.Grade30, GradeType.Exam, new DateOnly(2025, 6, 1)),
            userId: "owner");

        var updated = await _service.UpdateGradeAsync(student.Id, created.Id,
            new GradeUpdateDto(GradeValue.Grade50, GradeType.Credit, new DateOnly(2025, 6, 10)),
            userId: "owner");

        Assert.Equal(GradeValue.Grade50, updated!.Value);
        Assert.Equal(GradeType.Credit, updated.Type);
        Assert.Equal(ids.CourseId, updated.CourseId);
        Assert.Equal(ids.LecturerId, updated.LecturerId);
    }

    [Fact]
    public async Task UpdateGradeAsync_ByStranger_Throws()
    {
        var ids = await SeedDictionariesAsync();
        var student = await _service.AddStudentAsync(NewStudentDto(), userId: "owner");

        var created = await _service.AddGradeAsync(student.Id,
            new GradeCreateDto(ids.CourseId, ids.LecturerId, ids.YearId,
                GradeValue.Grade30, GradeType.Exam, new DateOnly(2025, 6, 1)),
            userId: "owner");

        await Assert.ThrowsAsync<ForbiddenOperationException>(() =>
            _service.UpdateGradeAsync(student.Id, created.Id,
                new GradeUpdateDto(GradeValue.Grade50, GradeType.Exam, new DateOnly(2025, 6, 2)),
                userId: "intruder"));
    }
}
