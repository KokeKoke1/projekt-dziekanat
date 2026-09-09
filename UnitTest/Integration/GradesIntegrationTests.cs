using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApplicationCore.DTOs.Auth;
using ApplicationCore.DTOs.University;
using ApplicationCore.Models.University;
using Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace UnitTest.Integration;

/// Testy dla wystawiania i odczytu ocen.
///
/// Powod istnienia tej klasy: przed poprawka POST oceny zwracal 201, a GET zawsze []
/// (Student.Grades bylo wylaczone z modelu EF przez Ignore()). Zaden test tego nie lapal,
/// bo testy dotyczyly wylacznie studentow i autoryzacji.
public class GradesIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public GradesIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // --- helpery ---

    private async Task<string> GetTokenAsync(string email)
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto(email, "Test@1234!", "Test", "User"));
        var resp = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginDto(email, "Test@1234!"));
        var token = await resp.Content.ReadFromJsonAsync<TokenDto>();
        return token!.AccessToken;
    }

    private void Authorize(string token) =>
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    /// Identyfikatory slownikowe bierzemy prosto z DbContextu, a nie z endpointu /api/debug -
    /// test nie ma zalezec od pomocniczego endpointu, ktory docelowo znika.
    private async Task<(Guid CourseId, Guid LecturerId, Guid YearId)> GetDictionaryIdsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UniversityDbContext>();
        var course = await db.Courses.FirstAsync();
        var lecturer = await db.Lecturers.FirstAsync();
        var year = await db.AcademicYears.FirstAsync();
        return (course.Id, lecturer.Id, year.Id);
    }

    private async Task<Guid> GetSeededStudentIdAsync(string lastName)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UniversityDbContext>();
        var student = await db.Students.FirstAsync(s => s.LastName == lastName);
        return student.Id;
    }

    private async Task<Guid> CreateStudentAsync(string email, string pesel)
    {
        var dto = new StudentCreateDto("Jan", "Oceniany", email, pesel, "INF", 2, StudentStatus.Active);
        var resp = await _client.PostAsJsonAsync("/api/students", dto);
        resp.EnsureSuccessStatusCode();
        var created = await resp.Content.ReadFromJsonAsync<StudentSummaryDto>();
        return created!.Id;
    }

    private static GradeCreateDto ValidGrade((Guid CourseId, Guid LecturerId, Guid YearId) ids) =>
        new(ids.CourseId, ids.LecturerId, ids.YearId,
            GradeValue.Grade45, GradeType.Exam, new DateOnly(2025, 6, 1));

    // --- regresja glownego bledu ---

    [Fact]
    public async Task AddGrade_ThenGetGrades_ReturnsGradeWithCourseAndLecturerNames()
    {
        Authorize(await GetTokenAsync("grade_roundtrip@test.pl"));
        var ids = await GetDictionaryIdsAsync();
        var studentId = await CreateStudentAsync("roundtrip@student.pl", "03010111111");

        var post = await _client.PostAsJsonAsync($"/api/students/{studentId}/grades", ValidGrade(ids));
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);

        var grades = await _client.GetFromJsonAsync<List<GradeSummaryDto>>($"/api/students/{studentId}/grades");

        Assert.NotNull(grades);
        var grade = Assert.Single(grades);
        Assert.Equal(GradeValue.Grade45, grade.Value);
        Assert.False(string.IsNullOrWhiteSpace(grade.CourseName), "Nazwa przedmiotu nie moze byc pusta.");
        Assert.False(string.IsNullOrWhiteSpace(grade.LecturerName), "Nazwisko wykladowcy nie moze byc puste.");
        Assert.False(string.IsNullOrWhiteSpace(grade.AcademicYear), "Rok akademicki nie moze byc pusty.");
    }

    [Fact]
    public async Task GetStudentById_IncludesGradesInDetail()
    {
        Authorize(await GetTokenAsync("grade_detail@test.pl"));
        var ids = await GetDictionaryIdsAsync();
        var studentId = await CreateStudentAsync("detail@student.pl", "03010122222");

        await _client.PostAsJsonAsync($"/api/students/{studentId}/grades", ValidGrade(ids));

        var detail = await _client.GetFromJsonAsync<StudentDetailDto>($"/api/students/{studentId}");

        Assert.NotNull(detail);
        Assert.Single(detail.Grades);
    }

    [Fact]
    public async Task GetGrades_SeededStudent_ReturnsSeededGrades()
    {
        // Seeder wpisuje Markowi Wisniewskiemu 4 oceny. Przed poprawka ten endpoint
        // zwracal [] juz na danych startowych - to widzial prowadzacy.
        var studentId = await GetSeededStudentIdAsync("Wiśniewski");

        var grades = await _client.GetFromJsonAsync<List<GradeSummaryDto>>($"/api/students/{studentId}/grades");

        Assert.NotNull(grades);
        Assert.Equal(4, grades.Count);
        Assert.All(grades, g => Assert.False(string.IsNullOrWhiteSpace(g.CourseName)));
    }

    // --- regresja bledu 500 zamiast 403 ---

    [Fact]
    public async Task UpdateGrade_ByOtherUser_Returns403NotServerError()
    {
        Authorize(await GetTokenAsync("grade_owner@test.pl"));
        var ids = await GetDictionaryIdsAsync();
        var studentId = await CreateStudentAsync("owner_grade@student.pl", "03010133333");

        var post = await _client.PostAsJsonAsync($"/api/students/{studentId}/grades", ValidGrade(ids));
        var created = await post.Content.ReadFromJsonAsync<GradeSummaryDto>();

        Authorize(await GetTokenAsync("grade_intruder@test.pl"));
        var update = new GradeUpdateDto(GradeValue.Grade50, GradeType.Exam, new DateOnly(2025, 6, 2));
        var resp = await _client.PutAsJsonAsync($"/api/students/{studentId}/grades/{created!.Id}", update);

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task UpdateGrade_ByCreator_ChangesValueButKeepsCourseAndLecturer()
    {
        Authorize(await GetTokenAsync("grade_editor@test.pl"));
        var ids = await GetDictionaryIdsAsync();
        var studentId = await CreateStudentAsync("editor@student.pl", "03010144444");

        var post = await _client.PostAsJsonAsync($"/api/students/{studentId}/grades", ValidGrade(ids));
        var created = await post.Content.ReadFromJsonAsync<GradeSummaryDto>();

        var update = new GradeUpdateDto(GradeValue.Grade50, GradeType.Credit, new DateOnly(2025, 6, 5));
        var resp = await _client.PutAsJsonAsync($"/api/students/{studentId}/grades/{created!.Id}", update);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var updated = await resp.Content.ReadFromJsonAsync<GradeSummaryDto>();

        Assert.Equal(GradeValue.Grade50, updated!.Value);
        Assert.Equal(GradeType.Credit, updated.Type);
        Assert.Equal(created.CourseId, updated.CourseId);
        Assert.Equal(created.LecturerId, updated.LecturerId);
        Assert.Equal(created.AcademicYear, updated.AcademicYear);
    }

    // --- kody bledow ---

    [Fact]
    public async Task AddGrade_Unauthorized_Returns401()
    {
        Authorize(await GetTokenAsync("grade_401_setup@test.pl"));
        var ids = await GetDictionaryIdsAsync();
        var studentId = await CreateStudentAsync("anon_grade@student.pl", "03010155555");

        _client.DefaultRequestHeaders.Authorization = null;
        var resp = await _client.PostAsJsonAsync($"/api/students/{studentId}/grades", ValidGrade(ids));

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task AddGrade_NonexistentStudent_Returns404()
    {
        Authorize(await GetTokenAsync("grade_404@test.pl"));
        var ids = await GetDictionaryIdsAsync();

        var resp = await _client.PostAsJsonAsync($"/api/students/{Guid.NewGuid()}/grades", ValidGrade(ids));

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task AddGrade_NonexistentCourse_Returns422()
    {
        Authorize(await GetTokenAsync("grade_422@test.pl"));
        var ids = await GetDictionaryIdsAsync();
        var studentId = await CreateStudentAsync("unproc@student.pl", "03010166666");

        var dto = new GradeCreateDto(Guid.NewGuid(), ids.LecturerId, ids.YearId,
            GradeValue.Grade40, GradeType.Exam, new DateOnly(2025, 6, 1));
        var resp = await _client.PostAsJsonAsync($"/api/students/{studentId}/grades", dto);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }

    [Fact]
    public async Task AddGrade_InvalidGradeValue_Returns400()
    {
        Authorize(await GetTokenAsync("grade_badvalue@test.pl"));
        var ids = await GetDictionaryIdsAsync();
        var studentId = await CreateStudentAsync("badvalue@student.pl", "03010177777");

        // 37 nie jest zadna z dozwolonych wartosci (20/30/35/40/45/50)
        var dto = new GradeCreateDto(ids.CourseId, ids.LecturerId, ids.YearId,
            (GradeValue)37, GradeType.Exam, new DateOnly(2025, 6, 1));
        var resp = await _client.PostAsJsonAsync($"/api/students/{studentId}/grades", dto);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task AddGrade_FutureIssueDate_Returns400()
    {
        Authorize(await GetTokenAsync("grade_future@test.pl"));
        var ids = await GetDictionaryIdsAsync();
        var studentId = await CreateStudentAsync("future@student.pl", "03010188888");

        var future = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        var dto = new GradeCreateDto(ids.CourseId, ids.LecturerId, ids.YearId,
            GradeValue.Grade40, GradeType.Exam, future);
        var resp = await _client.PostAsJsonAsync($"/api/students/{studentId}/grades", dto);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task UpdateGrade_NonexistentGrade_Returns404()
    {
        Authorize(await GetTokenAsync("grade_missing@test.pl"));
        var studentId = await CreateStudentAsync("missing_grade@student.pl", "03010199999");

        var update = new GradeUpdateDto(GradeValue.Grade40, GradeType.Exam, new DateOnly(2025, 6, 1));
        var resp = await _client.PutAsJsonAsync($"/api/students/{studentId}/grades/{Guid.NewGuid()}", update);

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }
}
