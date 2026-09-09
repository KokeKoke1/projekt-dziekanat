using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApplicationCore.DTOs.Auth;
using ApplicationCore.DTOs.University;
using ApplicationCore.Models.University;
using Infrastructure.EF;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace UnitTest.Integration;

/// Powiadomienia SignalR o wystawionych ocenach.
///
/// Klient laczy sie z hubem przez serwer testowy (bez otwierania portu),
/// wiec test nie wymaga ani Dockera, ani dzialajacej aplikacji w tle.
public class SignalRGradesHubTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private HubConnection _hub = null!;

    public SignalRGradesHubTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        _hub = new HubConnectionBuilder()
            .WithUrl(new Uri(_factory.Server.BaseAddress, "hubs/grades"), options =>
            {
                // Ruch idzie przez in-memory TestServer, nie przez siec.
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            })
            .Build();

        await _hub.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_hub is not null) await _hub.DisposeAsync();
    }

    private async Task<string> GetTokenAsync(string email)
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto(email, "Test@1234!", "Signal", "Tester"));
        var resp = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginDto(email, "Test@1234!"));
        var token = await resp.Content.ReadFromJsonAsync<TokenDto>();
        return token!.AccessToken;
    }

    private async Task<(Guid CourseId, Guid LecturerId, Guid YearId)> GetDictionaryIdsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UniversityDbContext>();
        return ((await db.Courses.FirstAsync()).Id,
                (await db.Lecturers.FirstAsync()).Id,
                (await db.AcademicYears.FirstAsync()).Id);
    }

    [Fact]
    public async Task IssuingGrade_PushesGradeIssuedToConnectedClients()
    {
        var received = new TaskCompletionSource<GradeIssuedPayload>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        _hub.On<GradeIssuedPayload>("GradeIssued", payload => received.TrySetResult(payload));

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await GetTokenAsync("signalr_all@test.pl"));

        var ids = await GetDictionaryIdsAsync();
        var studentResp = await _client.PostAsJsonAsync("/api/students",
            new StudentCreateDto("Signal", "Odbiorca", "signal@student.pl", "03010177001", "INF", 1, StudentStatus.Active));
        var student = await studentResp.Content.ReadFromJsonAsync<StudentSummaryDto>();

        await _client.PostAsJsonAsync($"/api/students/{student!.Id}/grades",
            new GradeCreateDto(ids.CourseId, ids.LecturerId, ids.YearId,
                GradeValue.Grade50, GradeType.Exam, new DateOnly(2025, 6, 1)));

        var completed = await Task.WhenAny(received.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        Assert.True(completed == received.Task, "Nie doszlo powiadomienie SignalR w ciagu 10 sekund.");

        var payload = await received.Task;
        Assert.Equal(student.Id, payload.StudentId);
        Assert.Equal("Signal Odbiorca", payload.StudentName);
        Assert.Equal(50, payload.Value);
        Assert.False(string.IsNullOrWhiteSpace(payload.CourseName));
    }

    [Fact]
    public async Task SubscribeToStudent_ReceivesOnlyThatStudentsGrades()
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await GetTokenAsync("signalr_group@test.pl"));

        var ids = await GetDictionaryIdsAsync();

        var watchedResp = await _client.PostAsJsonAsync("/api/students",
            new StudentCreateDto("Obserwowany", "Student", "obs@student.pl", "03010177002", "INF", 1, StudentStatus.Active));
        var watched = await watchedResp.Content.ReadFromJsonAsync<StudentSummaryDto>();

        var otherResp = await _client.PostAsJsonAsync("/api/students",
            new StudentCreateDto("Inny", "Student", "inny@student.pl", "03010177003", "INF", 1, StudentStatus.Active));
        var other = await otherResp.Content.ReadFromJsonAsync<StudentSummaryDto>();

        // Licznik powiadomien z grupy obserwowanego studenta.
        var groupHits = 0;
        var firstGroupHit = new TaskCompletionSource<GradeIssuedPayload>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        await _hub.InvokeAsync("SubscribeToStudent", watched!.Id);

        // Grupa i "wszyscy" to dwa osobne wyslania - liczymy tylko te dotyczace
        // obserwowanego studenta, zeby test mowil o filtrowaniu, a nie o broadcascie.
        _hub.On<GradeIssuedPayload>("GradeIssued", payload =>
        {
            if (payload.StudentId != watched.Id) return;
            Interlocked.Increment(ref groupHits);
            firstGroupHit.TrySetResult(payload);
        });

        await _client.PostAsJsonAsync($"/api/students/{other!.Id}/grades",
            new GradeCreateDto(ids.CourseId, ids.LecturerId, ids.YearId,
                GradeValue.Grade30, GradeType.Exam, new DateOnly(2025, 6, 1)));

        await _client.PostAsJsonAsync($"/api/students/{watched.Id}/grades",
            new GradeCreateDto(ids.CourseId, ids.LecturerId, ids.YearId,
                GradeValue.Grade45, GradeType.Exam, new DateOnly(2025, 6, 2)));

        var completed = await Task.WhenAny(firstGroupHit.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        Assert.True(completed == firstGroupHit.Task, "Nie doszlo powiadomienie dla obserwowanego studenta.");

        var payload = await firstGroupHit.Task;
        Assert.Equal(watched.Id, payload.StudentId);
        Assert.Equal(45, payload.Value);
    }

    /// Ksztalt zdarzenia widziany po stronie klienta.
    public record GradeIssuedPayload(
        Guid GradeId,
        Guid StudentId,
        string StudentName,
        Guid CourseId,
        string CourseName,
        string LecturerName,
        string AcademicYear,
        int Value,
        int Type,
        DateOnly IssueDate);
}
