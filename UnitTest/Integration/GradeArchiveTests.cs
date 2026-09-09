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

/// Zachowanie aplikacji, gdy MongoDB i RabbitMQ sa wylaczone.
///
/// To jest scenariusz domyslny: projekt po sklonowaniu ma obie integracje
/// wylaczone, zeby dalo sie go uruchomic bez Dockera. Testy pilnuja, ze w tym
/// trybie aplikacja nie tylko nie wywala sie, ale tez mowi wprost, czego brakuje.
public class GradeArchiveTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GradeArchiveTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Theory]
    [InlineData("/api/v2/grades")]
    [InlineData("/api/v2/grades/statistics")]
    public async Task ArchiveEndpoints_WithMongoDisabled_Return503WithInstruction(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.Contains("MongoDb", problem!.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("docker compose", problem.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ArchiveByStudent_WithMongoDisabled_Returns503()
    {
        var response = await _client.GetAsync($"/api/v2/grades/student/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task IssuingGrade_WorksWithBrokerAndMongoDisabled()
    {
        // Sedno fail-soft: brak RabbitMQ i Mongo nie moze przeszkodzic
        // w wystawieniu oceny, bo zrodlem prawdy jest baza relacyjna.
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto("archive_offline@test.pl", "Test@1234!", "Off", "Line"));
        var login = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginDto("archive_offline@test.pl", "Test@1234!"));
        var token = await login.Content.ReadFromJsonAsync<TokenDto>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UniversityDbContext>();
        var courseId = (await db.Courses.FirstAsync()).Id;
        var lecturerId = (await db.Lecturers.FirstAsync()).Id;
        var yearId = (await db.AcademicYears.FirstAsync()).Id;

        var studentResp = await _client.PostAsJsonAsync("/api/students",
            new StudentCreateDto("Bez", "Brokera", "bez.brokera@student.pl", "03010188001", "INF", 1, StudentStatus.Active));
        var student = await studentResp.Content.ReadFromJsonAsync<StudentSummaryDto>();

        var gradeResp = await _client.PostAsJsonAsync($"/api/students/{student!.Id}/grades",
            new GradeCreateDto(courseId, lecturerId, yearId,
                GradeValue.Grade40, GradeType.Exam, new DateOnly(2025, 6, 1)));

        Assert.Equal(HttpStatusCode.Created, gradeResp.StatusCode);

        var grades = await _client.GetFromJsonAsync<List<GradeSummaryDto>>($"/api/students/{student.Id}/grades");
        Assert.Single(grades!);
    }

    private record ProblemResponse(string? Title, string? Detail, int? Status);
}
