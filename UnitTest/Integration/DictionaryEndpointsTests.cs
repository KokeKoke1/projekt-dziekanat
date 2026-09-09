using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApplicationCore.DTOs.Auth;
using ApplicationCore.DTOs.University;
using Xunit;

namespace UnitTest.Integration;

/// Endpointy slownikowe dziekanatu (wykladowcy, przedmioty, lata, kierunki).
/// Zastapily endpoint /api/debug, ktory zrzucal cala baze bez autoryzacji.
///
/// Sprawdzaja tez, ze polityki AppPolicies sa faktycznie egzekwowane - wczesniej
/// byly zadeklarowane w Program.cs i nieuzyte na zadnym endpoincie.
public class DictionaryEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public DictionaryEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        resp.EnsureSuccessStatusCode();
        var token = await resp.Content.ReadFromJsonAsync<TokenDto>();
        return token!.AccessToken;
    }

    private async Task<string> RegisterPlainUserAsync(string email)
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto(email, "Test@1234!", "Zwykly", "User"));
        return await LoginAsync(email, "Test@1234!");
    }

    private void Authorize(string? token) =>
        _client.DefaultRequestHeaders.Authorization =
            token is null ? null : new AuthenticationHeaderValue("Bearer", token);

    // --- odczyt publiczny ---

    [Fact]
    public async Task GetCourses_Anonymous_ReturnsSeededCourses()
    {
        Authorize(null);
        var courses = await _client.GetFromJsonAsync<List<CourseDto>>("/api/courses");

        // Bez sztywnej liczby - testy w tej klasie dziela jedna baze i czesc z nich
        // dokłada wlasne rekordy. Sprawdzamy, ze dane z seedera sa obecne.
        Assert.NotNull(courses);
        Assert.True(courses.Count >= 6, $"Oczekiwano co najmniej 6 przedmiotow, bylo {courses.Count}.");
        Assert.Contains(courses, c => c.Code == "INF101");
        Assert.Contains(courses, c => c.Code == "INF201");
    }

    [Fact]
    public async Task GetLecturers_Anonymous_ReturnsSeededLecturers()
    {
        Authorize(null);
        var lecturers = await _client.GetFromJsonAsync<List<LecturerSummaryDto>>("/api/lecturers");

        Assert.NotNull(lecturers);
        Assert.True(lecturers.Count >= 3, $"Oczekiwano co najmniej 3 wykladowcow, bylo {lecturers.Count}.");
        Assert.Contains(lecturers, l => l.FullName == "Jan Kowalski");
        Assert.Contains(lecturers, l => l.FullName == "Anna Nowak");
    }

    [Fact]
    public async Task GetAcademicYearsAndPrograms_Anonymous_ReturnOk()
    {
        Authorize(null);

        var years = await _client.GetFromJsonAsync<List<AcademicYearDto>>("/api/academic-years");
        var programs = await _client.GetFromJsonAsync<List<DegreeProgramDto>>("/api/degree-programs");

        Assert.Contains(years!, y => y.Name == "2023/2024");
        Assert.Contains(years!, y => y.Name == "2024/2025");
        Assert.Contains(programs!, p => p.Code == "INF");
        Assert.Contains(programs!, p => p.Code == "ZIF");
    }

    [Fact]
    public async Task DebugEndpoint_IsGone()
    {
        Authorize(null);
        var resp = await _client.GetAsync("/api/debug");

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    // --- polityki autoryzacji ---

    [Fact]
    public async Task CreateCourse_Anonymous_Returns401()
    {
        Authorize(null);
        var resp = await _client.PostAsJsonAsync("/api/courses", new CourseCreateDto("Testowy", "TST101", 3));

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task CreateCourse_PlainUser_Returns403()
    {
        Authorize(await RegisterPlainUserAsync("zwykly_kurs@test.pl"));
        var resp = await _client.PostAsJsonAsync("/api/courses", new CourseCreateDto("Testowy", "TST102", 3));

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task CreateCourse_Staff_Returns201()
    {
        Authorize(await LoginAsync("dziekanat@wsei.edu.pl", "Dziekanat@123!"));
        var resp = await _client.PostAsJsonAsync("/api/courses", new CourseCreateDto("Kryptografia", "INF501", 5));

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var created = await resp.Content.ReadFromJsonAsync<CourseDto>();
        Assert.Equal("INF501", created!.Code);
    }

    [Fact]
    public async Task CreateLecturer_Admin_Returns201()
    {
        Authorize(await LoginAsync("admin@wsei.edu.pl", "Admin@123!"));
        var dto = new LecturerCreateDto("dr", "Ewa", "Testowa", "e.testowa@wsei.edu.pl", "85010112345", "Informatyki");

        var resp = await _client.PostAsJsonAsync("/api/lecturers", dto);

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var created = await resp.Content.ReadFromJsonAsync<LecturerDetailDto>();
        Assert.Equal("Ewa", created!.FirstName);
    }

    [Fact]
    public async Task DeleteLecturer_Staff_Returns403_BecausePolicyIsAdminOnly()
    {
        // Pracownik dziekanatu moze dodawac i edytowac, ale nie usuwac.
        Authorize(await LoginAsync("dziekanat@wsei.edu.pl", "Dziekanat@123!"));
        var resp = await _client.DeleteAsync($"/api/lecturers/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task UpdateCourse_Staff_UpdatesCourse()
    {
        Authorize(await LoginAsync("dziekanat@wsei.edu.pl", "Dziekanat@123!"));

        var post = await _client.PostAsJsonAsync("/api/courses", new CourseCreateDto("Do zmiany", "TST201", 2));
        var created = await post.Content.ReadFromJsonAsync<CourseDto>();

        var resp = await _client.PutAsJsonAsync($"/api/courses/{created!.Id}",
            new CourseUpdateDto("Po zmianie", "TST202", 4));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var updated = await resp.Content.ReadFromJsonAsync<CourseDto>();
        Assert.Equal("Po zmianie", updated!.Name);
        Assert.Equal(4, updated.Ects);
    }

    [Fact]
    public async Task GetCourseById_Nonexistent_Returns404()
    {
        Authorize(null);
        var resp = await _client.GetAsync($"/api/courses/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }
}
