using System.Text;
using ApplicationCore.Auth;
using ApplicationCore.Interfaces.Auth;
using ApplicationCore.Interfaces.Messaging;
using ApplicationCore.Interfaces.University;
using ApplicationCore.Services;
using BackendLab01.Grpc;
using BackendLab01.Hubs;
using Infrastructure.Messaging;
using Infrastructure.Mongo;
using ApplicationCore.Validators;
using BackendLab01;
using BackendLab01.Exceptions;
using FluentValidation;
using FluentValidation.AspNetCore;
using Infrastructure.EF;
using Infrastructure.Identity;
using Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// EF Core + SQLite
builder.Services.AddDbContext<UniversityDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(opt =>
{
    opt.Password.RequireDigit = true;
    opt.Password.RequireLowercase = true;
    opt.Password.RequireUppercase = true;
    opt.Password.RequireNonAlphanumeric = true;
    opt.Password.RequiredLength = 8;
})
.AddEntityFrameworkStores<UniversityDbContext>()
.AddDefaultTokenProviders();

// JWT
var jwtSection = builder.Configuration.GetSection("JwtSettings");
builder.Services.Configure<JwtSettings>(jwtSection);
var jwtSettings = jwtSection.Get<JwtSettings>()!;

// Fail fast: pusty albo zbyt krotki klucz oznacza brak konfiguracji, a nie
// "aplikacja dziala, tylko tokeny sa slabe". HMAC-SHA256 wymaga min. 32 bajtow.
if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey) || jwtSettings.SecretKey.Length < 32)
{
    throw new InvalidOperationException(
        "Brak poprawnego JwtSettings:SecretKey (wymagane min. 32 znaki). " +
        "Ustaw zmienna srodowiskowa JwtSettings__SecretKey albo uzyj 'dotnet user-secrets'.");
}

builder.Services.AddAuthentication(opt =>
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
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey))
    };
});

builder.Services.AddAuthorization(opt =>
{
    opt.AddPolicy(AppPolicies.AdminOnly, p => p.RequireRole(AppRoles.Admin));
    opt.AddPolicy(AppPolicies.StaffOrAdmin, p => p.RequireRole(AppRoles.Admin, AppRoles.Staff));
});

// App services
builder.Services.AddScoped<IUniversityUnitOfWork, EfUniversityUnitOfWork>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<ILecturerService, LecturerService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IAcademicYearService, AcademicYearService>();
builder.Services.AddScoped<IDegreeProgramService, DegreeProgramService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<UniversitySeeder>();

// Powiadomienia o wystawionych ocenach.
// StudentService zna tylko IGradeEventPublisher; kanaly sa doklejane tutaj,
// a Composite rozsyla zdarzenie do wszystkich wlaczonych.
builder.Services.Configure<RabbitMqSettings>(
    builder.Configuration.GetSection(RabbitMqSettings.SectionName));

builder.Services.AddSignalR();
builder.Services.AddScoped<IGradeNotificationChannel, SignalRGradeNotifier>();

var rabbitEnabled = builder.Configuration
    .GetSection(RabbitMqSettings.SectionName).GetValue<bool>("Enabled");

if (rabbitEnabled)
{
    // Singleton - polaczenie z brokerem jest podtrzymywane miedzy zadaniami.
    builder.Services.AddSingleton<IGradeNotificationChannel, RabbitMqGradeEventPublisher>();
}

// MongoDB - archiwum ocen i model odczytowy dla /api/v2/grades
builder.Services.Configure<MongoSettings>(
    builder.Configuration.GetSection(MongoSettings.SectionName));

var mongoEnabled = builder.Configuration
    .GetSection(MongoSettings.SectionName).GetValue<bool>("Enabled");

if (mongoEnabled)
{
    builder.Services.AddSingleton<MongoGradeArchive>();
    builder.Services.AddSingleton<IGradeArchive>(sp => sp.GetRequiredService<MongoGradeArchive>());
    builder.Services.AddSingleton<IGradeNotificationChannel>(sp => sp.GetRequiredService<MongoGradeArchive>());
}
else
{
    builder.Services.AddSingleton<IGradeArchive, UnavailableGradeArchive>();
}

builder.Services.AddScoped<IGradeEventPublisher, CompositeGradeEventPublisher>();

// Validation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<StudentCreateDtoValidator>();

// Exception handling
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

// AutoMapper
builder.Services.AddAutoMapper(typeof(BackendLab01.Mapper.UniversityMappingProfile));

// Web
builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddGrpc();
builder.Services.AddEndpointsApiExplorer();

// Swagger z JWT
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Dziekanat API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Wpisz token JWT: Bearer {token}"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Seed bazy
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<UniversitySeeder>();
    await seeder.SeedAsync();
}

app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
    app.UseHsts();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapRazorPages();
app.MapControllers();
app.MapHub<GradesHub>("/hubs/grades");
app.MapGrpcService<StudentsGrpcService>();

// Endpoint /api/debug usuniety - zrzucal cala baze publicznie, bez autoryzacji.
// Identyfikatory slownikowe pobiera sie teraz z normalnych zasobow REST:
// GET /api/courses, /api/lecturers, /api/academic-years, /api/degree-programs

app.Run();

public partial class Program { }
