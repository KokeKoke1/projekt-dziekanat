using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApplicationCore.DTOs.Auth;
using ApplicationCore.DTOs.University;
using ApplicationCore.Models.University;
using Xunit;

namespace UnitTest.Integration;

public class StudentsIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public StudentsIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<string> GetTokenAsync(string email = "student_test@test.pl")
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto(email, "Test@1234!", "Test", "User"));
        var resp = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginDto(email, "Test@1234!"));
        var token = await resp.Content.ReadFromJsonAsync<TokenDto>();
        return token!.AccessToken;
    }

    [Fact]
    public async Task GetStudents_Anonymous_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/students?page=1&size=10");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateStudent_Authorized_Returns201()
    {
        var token = await GetTokenAsync("create@test.pl");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dto = new StudentCreateDto("Marek", "Testowy", "m.testowy@student.pl", "03010134999", "INF", 2, StudentStatus.Active);
        var response = await _client.PostAsJsonAsync("/api/students", dto);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<StudentSummaryDto>();
        Assert.Equal("Marek", created!.FirstName);
    }

    [Fact]
    public async Task CreateStudent_Unauthorized_Returns401()
    {
        _client.DefaultRequestHeaders.Authorization = null;
        var dto = new StudentCreateDto("X", "Y", "x@y.pl", "03010134888", "INF", 1, StudentStatus.Active);
        var response = await _client.PostAsJsonAsync("/api/students", dto);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateStudent_InvalidData_Returns400()
    {
        var token = await GetTokenAsync("invalid@test.pl");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dto = new StudentCreateDto("", "X", "zly-email", "123", "", 9, StudentStatus.Active);
        var response = await _client.PostAsJsonAsync("/api/students", dto);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetStudentById_NotFound_Returns404()
    {
        var response = await _client.GetAsync($"/api/students/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateStudent_ByOtherUser_Returns403()
    {
        var token1 = await GetTokenAsync("owner@test.pl");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token1);

        var createDto = new StudentCreateDto("Wlasciciel", "Studenta", "w@test.pl", "03010134777", "INF", 1, StudentStatus.Active);
        var created = await (await _client.PostAsJsonAsync("/api/students", createDto)).Content.ReadFromJsonAsync<StudentSummaryDto>();

        var token2 = await GetTokenAsync("intruder@test.pl");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token2);

        var updateDto = new StudentUpdateDto("Hacker", "X", "h@x.pl", "INF", 2, StudentStatus.Active);
        var response = await _client.PutAsJsonAsync($"/api/students/{created!.Id}", updateDto);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteStudent_ByCreator_Returns204()
    {
        var token = await GetTokenAsync("deleter@test.pl");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dto = new StudentCreateDto("Do", "Usuniecia", "del@test.pl", "03010134666", "INF", 1, StudentStatus.Active);
        var created = await (await _client.PostAsJsonAsync("/api/students", dto)).Content.ReadFromJsonAsync<StudentSummaryDto>();

        var response = await _client.DeleteAsync($"/api/students/{created!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
