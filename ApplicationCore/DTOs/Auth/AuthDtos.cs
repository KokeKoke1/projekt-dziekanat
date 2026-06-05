namespace ApplicationCore.DTOs.Auth;

public record RegisterDto(string Email, string Password, string FirstName, string LastName);
public record LoginDto(string Email, string Password);
public record TokenDto(string AccessToken, string RefreshToken, DateTime ExpiresAt);
public record RefreshTokenDto(string RefreshToken);
