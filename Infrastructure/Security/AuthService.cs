using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ApplicationCore.Auth;
using ApplicationCore.DTOs.Auth;
using ApplicationCore.Interfaces.Auth;
using Infrastructure.EF;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Security;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UniversityDbContext _db;
    private readonly JwtSettings _jwt;

    public AuthService(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, UniversityDbContext db, IOptions<JwtSettings> jwt)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _db = db;
        _jwt = jwt.Value;
    }

    public async Task<TokenDto> RegisterAsync(RegisterDto dto)
    {
        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FirstName = dto.FirstName,
            LastName = dto.LastName
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));

        if (!await _roleManager.RoleExistsAsync(AppRoles.User))
            await _roleManager.CreateAsync(new IdentityRole(AppRoles.User));

        await _userManager.AddToRoleAsync(user, AppRoles.User);
        return await GenerateTokensAsync(user);
    }

    public async Task<TokenDto> LoginAsync(LoginDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email)
            ?? throw new UnauthorizedAccessException("Nieprawidłowy email lub hasło.");

        if (!await _userManager.CheckPasswordAsync(user, dto.Password))
            throw new UnauthorizedAccessException("Nieprawidłowy email lub hasło.");

        return await GenerateTokensAsync(user);
    }

    public async Task<TokenDto> RefreshAsync(RefreshTokenDto dto)
    {
        var stored = await _db.RefreshTokens
            .FirstOrDefaultAsync(r => r.Token == dto.RefreshToken && !r.IsRevoked)
            ?? throw new UnauthorizedAccessException("Nieprawidłowy refresh token.");

        if (stored.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedAccessException("Refresh token wygasł.");

        stored.IsRevoked = true;
        await _db.SaveChangesAsync();

        var user = await _userManager.FindByIdAsync(stored.UserId)
            ?? throw new UnauthorizedAccessException("Użytkownik nie istnieje.");

        return await GenerateTokensAsync(user);
    }

    public async Task RevokeAsync(RefreshTokenDto dto)
    {
        var stored = await _db.RefreshTokens
            .FirstOrDefaultAsync(r => r.Token == dto.RefreshToken && !r.IsRevoked)
            ?? throw new UnauthorizedAccessException("Nieprawidłowy refresh token.");

        stored.IsRevoked = true;
        await _db.SaveChangesAsync();
    }

    private async Task<TokenDto> GenerateTokensAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email!),
            new(ClaimTypes.Name, user.FullName)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddMinutes(_jwt.AccessTokenExpiryMinutes);

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds
        );

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        _db.RefreshTokens.Add(new RefreshToken
        {
            Token = refreshToken,
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenExpiryDays)
        });
        await _db.SaveChangesAsync();

        return new TokenDto(accessToken, refreshToken, expires);
    }
}
