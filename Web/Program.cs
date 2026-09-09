using ApplicationCore.Interfaces.Identity;
using ApplicationCore.Interfaces.Messaging;
using ApplicationCore.Module;
using Dziekanat.Exceptions;
using Dziekanat.Grpc;
using Dziekanat.Hubs;
using Infrastructure;
using Infrastructure.Security;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// --- konfiguracja JWT ---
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

// --- moduly aplikacji (Lab 6) ---
builder.Services.AddUniversityEfModule(builder.Configuration);   // EF Core, Identity, repozytoria, serwisy
builder.Services.AddUniversityJwt(jwtSettings);                  // uwierzytelnianie i polityki
builder.Services.AddUniversityMessaging(builder.Configuration);  // RabbitMQ, MongoDB
builder.Services.AddStudentsModule();                            // walidatory FluentValidation

// SignalR nalezy do warstwy webowej, wiec rejestrujemy go tutaj,
// a nie w module infrastruktury.
builder.Services.AddSignalR();
builder.Services.AddScoped<IGradeNotificationChannel, SignalRGradeNotifier>();

// --- obsluga bledow ---
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

// --- warstwa webowa ---
builder.Services.AddAutoMapper(typeof(Dziekanat.Mapper.UniversityMappingProfile));
builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddGrpc();
builder.Services.AddEndpointsApiExplorer();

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

// Dane startowe - idempotentne, uzupelniaja tylko to, czego brakuje.
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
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
