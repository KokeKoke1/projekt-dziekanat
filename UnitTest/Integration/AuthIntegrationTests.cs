using System.Net;
using System.Net.Http.Json;
using ApplicationCore.DTOs.Auth;
using Xunit;

namespace UnitTest.Integration;

public class AuthIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_ValidData_ReturnsTokens()
    {
        var dto = new RegisterDto("test@test.pl", "Test@1234!", "Jan", "Testowy");
        var response = await _client.PostAsJsonAsync("/api/auth/register", dto);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = await response.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(token);
        Assert.NotEmpty(token!.AccessToken);
        Assert.NotEmpty(token.RefreshToken);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokens()
    {
        var register = new RegisterDto("login@test.pl", "Test@1234!", "Anna", "Testowa");
        await _client.PostAsJsonAsync("/api/auth/register", register);

        var login = new LoginDto("login@test.pl", "Test@1234!");
        var response = await _client.PostAsJsonAsync("/api/auth/login", login);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = await response.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(token?.AccessToken);
    }

    [Fact]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized()
    {
        var login = new LoginDto("niemakogo@test.pl", "ZleHaslo@1!");
        var response = await _client.PostAsJsonAsync("/api/auth/login", login);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto("zlehaslo@test.pl", "Test@1234!", "Ewa", "Testowa"));

        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginDto("zlehaslo@test.pl", "CalkiemInne@9!"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_UsedTokenTwice_SecondAttemptFails()
    {
        var regResp = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto("jednorazowy@test.pl", "Test@1234!", "Jan", "Jednorazowy"));
        var tokens = await regResp.Content.ReadFromJsonAsync<TokenDto>();

        var first = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenDto(tokens!.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        // Refresh token jest jednorazowy - drugie uzycie tego samego musi zostac odrzucone.
        var second = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenDto(tokens.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
    }

    [Fact]
    public async Task Revoke_ThenRefresh_ReturnsUnauthorized()
    {
        var regResp = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto("wylogowany@test.pl", "Test@1234!", "Piotr", "Wylogowany"));
        var tokens = await regResp.Content.ReadFromJsonAsync<TokenDto>();

        var revoke = await _client.PostAsJsonAsync("/api/auth/revoke", new RefreshTokenDto(tokens!.RefreshToken));
        Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);

        var refresh = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenDto(tokens.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Refresh_ValidToken_ReturnsNewTokens()
    {
        var register = new RegisterDto("refresh@test.pl", "Test@1234!", "Piotr", "Odswiezony");
        var regResp = await _client.PostAsJsonAsync("/api/auth/register", register);
        var tokens = await regResp.Content.ReadFromJsonAsync<TokenDto>();

        var response = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenDto(tokens!.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var newTokens = await response.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotEmpty(newTokens!.AccessToken);
    }
}
