using System.Text;
using ApplicationCore.Auth;
using ApplicationCore.Interfaces.Auth;
using ApplicationCore.Interfaces.Identity;
using ApplicationCore.Interfaces.Messaging;
using ApplicationCore.Interfaces.University;
using ApplicationCore.Services;
using Infrastructure.EF;
using Infrastructure.EF.Repositories;
using Infrastructure.Identity;
using Infrastructure.Memory;
using Infrastructure.Messaging;
using Infrastructure.Mongo;
using Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure;

/// Rejestracja calej infrastruktury dziekanatu w jednym miejscu (Lab 6).
///
/// Dzieki temu Program.cs sklada aplikacje z modulow zamiast wyliczac
/// kilkadziesiat pojedynczych AddScoped.
public static class UniversityInfrastructureModule
{
    /// Baza relacyjna: EF Core + SQLite, Identity, repozytoria, Unit of Work, serwisy.
    public static IServiceCollection AddUniversityEfModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<UniversityDbContext>(opt =>
            opt.UseSqlite(configuration.GetConnectionString("DefaultConnection")));

        services.AddIdentity<AppUser, AppRole>(opt =>
            {
                opt.Password.RequireDigit = true;
                opt.Password.RequireLowercase = true;
                opt.Password.RequireUppercase = true;
                opt.Password.RequireNonAlphanumeric = true;
                opt.Password.RequiredLength = 8;
                opt.User.RequireUniqueEmail = true;
                opt.Lockout.MaxFailedAccessAttempts = 5;
                opt.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<UniversityDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IUniversityUnitOfWork, EfUniversityUnitOfWork>();

        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<ILecturerService, LecturerService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<IAcademicYearService, AcademicYearService>();
        services.AddScoped<IDegreeProgramService, DegreeProgramService>();
        services.AddScoped<IAuthService, AuthService>();

        services.AddScoped<UniversitySeeder>();
        services.AddScoped<IDataSeeder>(sp => sp.GetRequiredService<UniversitySeeder>());

        return services;
    }

    /// Wariant w pamieci - te same interfejsy, inna implementacja (Lab 2/3).
    /// Uzywany w testach jednostkowych, ktore nie potrzebuja bazy.
    public static IServiceCollection AddUniversityMemoryModule(this IServiceCollection services)
    {
        services.AddSingleton<IUniversityUnitOfWork, UniversityUnitOfWork>();
        services.AddSingleton<IStudentService, StudentService>();
        services.AddSingleton<ILecturerService, LecturerService>();
        services.AddSingleton<ICourseService, CourseService>();
        services.AddSingleton<IAcademicYearService, AcademicYearService>();
        services.AddSingleton<IDegreeProgramService, DegreeProgramService>();
        services.AddSingleton<IGradeEventPublisher, NullGradeEventPublisher>();

        return services;
    }

    /// Uwierzytelnianie JWT i polityki autoryzacji (Lab 7).
    public static IServiceCollection AddUniversityJwt(
        this IServiceCollection services,
        JwtSettings jwt)
    {
        services.AddAuthentication(opt =>
            {
                opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(opt =>
            {
                opt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),

                    // Domyslne 5 minut tolerancji sprawia, ze token "wazny 15 minut"
                    // dziala faktycznie 20 - przy tak krotkim czasie zycia to duzo.
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization(opt =>
        {
            opt.AddPolicy(AppPolicies.AdminOnly, p => p.RequireRole(AppRoles.Admin));
            opt.AddPolicy(AppPolicies.StaffOrAdmin, p => p.RequireRole(AppRoles.Admin, AppRoles.Staff));

            // Konto dezaktywowane lub zablokowane nie przechodzi, nawet z waznym tokenem.
            opt.AddPolicy(AppPolicies.ActiveUser, p => p
                .RequireAuthenticatedUser()
                .RequireClaim("status", nameof(ApplicationCore.Models.Identity.SystemUserStatus.Active)));
        });

        return services;
    }

    /// Powiadomienia o wystawionych ocenach: SignalR, RabbitMQ, MongoDB.
    /// Kanaly opcjonalne wlaczaja sie tylko wtedy, gdy sa wlaczone w konfiguracji.
    public static IServiceCollection AddUniversityMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<RabbitMqSettings>(configuration.GetSection(RabbitMqSettings.SectionName));
        services.Configure<MongoSettings>(configuration.GetSection(MongoSettings.SectionName));

        if (configuration.GetSection(RabbitMqSettings.SectionName).GetValue<bool>("Enabled"))
        {
            // Singleton - polaczenie z brokerem jest podtrzymywane miedzy zadaniami.
            services.AddSingleton<IGradeNotificationChannel, RabbitMqGradeEventPublisher>();
        }

        if (configuration.GetSection(MongoSettings.SectionName).GetValue<bool>("Enabled"))
        {
            services.AddSingleton<MongoGradeArchive>();
            services.AddSingleton<IGradeArchive>(sp => sp.GetRequiredService<MongoGradeArchive>());
            services.AddSingleton<IGradeNotificationChannel>(sp => sp.GetRequiredService<MongoGradeArchive>());
        }
        else
        {
            services.AddSingleton<IGradeArchive, UnavailableGradeArchive>();
        }

        services.AddScoped<IGradeEventPublisher, CompositeGradeEventPublisher>();

        return services;
    }
}
