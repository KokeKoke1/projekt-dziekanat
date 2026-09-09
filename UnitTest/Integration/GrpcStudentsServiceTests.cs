using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApplicationCore.DTOs.Auth;
using ApplicationCore.DTOs.University;
using ApplicationCore.Models.University;
using Dziekanat.Grpc;
using Grpc.Core;
using Grpc.Net.Client;
using Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace UnitTest.Integration;

/// Usluga gRPC dziekanatu (Lab 10).
///
/// Kanal gRPC jest podpiety pod in-memory TestServer, wiec test nie wymaga
/// uruchomionej aplikacji ani otwartego portu.
public class GrpcStudentsServiceTests : IClassFixture<CustomWebApplicationFactory>, IDisposable
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private readonly GrpcChannel _channel;
    private readonly StudentsService.StudentsServiceClient _grpc;

    public GrpcStudentsServiceTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();

        _channel = GrpcChannel.ForAddress(factory.Server.BaseAddress, new GrpcChannelOptions
        {
            HttpHandler = factory.Server.CreateHandler()
        });

        _grpc = new StudentsService.StudentsServiceClient(_channel);
    }

    public void Dispose() => _channel.Dispose();

    private async Task<string> GetTokenAsync(string email)
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto(email, "Test@1234!", "Grpc", "Tester"));
        var resp = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginDto(email, "Test@1234!"));
        var token = await resp.Content.ReadFromJsonAsync<TokenDto>();
        return token!.AccessToken;
    }

    private async Task<Guid> GetSeededStudentIdAsync(string lastName)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UniversityDbContext>();
        return (await db.Students.FirstAsync(s => s.LastName == lastName)).Id;
    }

    [Fact]
    public async Task ListStudents_ReturnsSeededStudents()
    {
        var reply = await _grpc.ListStudentsAsync(new ListStudentsRequest { Page = 1, Size = 10 });

        Assert.True(reply.TotalCount >= 6, $"Oczekiwano co najmniej 6 studentow, bylo {reply.TotalCount}.");
        Assert.NotEmpty(reply.Students);
        Assert.All(reply.Students, s => Assert.False(string.IsNullOrWhiteSpace(s.LastName)));
    }

    [Fact]
    public async Task GetStudent_ReturnsStudentDetails()
    {
        var id = await GetSeededStudentIdAsync("Wiśniewski");

        var reply = await _grpc.GetStudentAsync(new StudentRequest { StudentId = id.ToString() });

        Assert.Equal(id.ToString(), reply.Id);
        Assert.Equal("Marek", reply.FirstName);
        Assert.Equal("Wiśniewski", reply.LastName);
        Assert.Equal("INF", reply.ProgramCode);
    }

    [Fact]
    public async Task GetGrades_ReturnsGradesWithAverage()
    {
        // Seeder wystawil Markowi 4 oceny: 4.5, 4.0, 3.5, 5.0 -> srednia 4.25
        var id = await GetSeededStudentIdAsync("Wiśniewski");

        var reply = await _grpc.GetGradesAsync(new StudentRequest { StudentId = id.ToString() });

        Assert.Equal(4, reply.Grades.Count);
        Assert.Equal(4.25, reply.Average, precision: 2);
        Assert.All(reply.Grades, g =>
        {
            Assert.False(string.IsNullOrWhiteSpace(g.CourseName));
            Assert.False(string.IsNullOrWhiteSpace(g.ValueName));
        });
    }

    [Fact]
    public async Task GetStudent_Nonexistent_ThrowsNotFound()
    {
        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _grpc.GetStudentAsync(new StudentRequest { StudentId = Guid.NewGuid().ToString() }).ResponseAsync);

        Assert.Equal(StatusCode.NotFound, ex.StatusCode);
    }

    [Fact]
    public async Task GetStudent_MalformedId_ThrowsInvalidArgument()
    {
        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _grpc.GetStudentAsync(new StudentRequest { StudentId = "to-nie-jest-guid" }).ResponseAsync);

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
    }

    [Fact]
    public async Task GradeIssuedOverRest_IsVisibleOverGrpc()
    {
        // Ta sama logika za REST i za gRPC - ocena wystawiona przez API
        // musi byc widoczna w odpowiedzi gRPC.
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await GetTokenAsync("grpc_cross@test.pl"));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UniversityDbContext>();
        var courseId = (await db.Courses.FirstAsync()).Id;
        var lecturerId = (await db.Lecturers.FirstAsync()).Id;
        var yearId = (await db.AcademicYears.FirstAsync()).Id;

        var studentResp = await _client.PostAsJsonAsync("/api/students",
            new StudentCreateDto("Grpc", "Krzyzowy", "grpc.cross@student.pl", "03010199001", "INF", 1, StudentStatus.Active));
        var student = await studentResp.Content.ReadFromJsonAsync<StudentSummaryDto>();

        await _client.PostAsJsonAsync($"/api/students/{student!.Id}/grades",
            new GradeCreateDto(courseId, lecturerId, yearId,
                GradeValue.Grade50, GradeType.Exam, new DateOnly(2025, 6, 1)));

        var reply = await _grpc.GetGradesAsync(new StudentRequest { StudentId = student.Id.ToString() });

        var grade = Assert.Single(reply.Grades);
        Assert.Equal(5.0, grade.Value, precision: 2);
        Assert.Equal("bardzo dobry", grade.ValueName);
    }
}
